using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Application.Organizations;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

// Each operation is a single save, so its movements and copy changes land together or not at all
public sealed class StockMovementService(
    IAppDbContext db, ICurrentAccount current, AccessGuard guard, CatalogAccess catalog, LibraryService libraries, CopyService copies, LabelService labels)
{
    private static readonly MovementReason[] EntryReasons = [MovementReason.Purchase, MovementReason.Donation, MovementReason.Other];

    // Transfers have their own operation
    private static readonly MovementReason[] ExitReasons = [MovementReason.Loss, MovementReason.Damage, MovementReason.Discard, MovementReason.Other];

    private static readonly SortFields<StockMovement> Sort = new SortFields<StockMovement>()
        .Add("id", movement => movement.Id)
        .Add("createdAt", movement => movement.CreatedAt);

    public async Task<PagedResponse<StockMovementSummaryResponse>> FindAllAsync(
        long libraryId, StockMovementFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        return await db.StockMovements
            .Where(movement => movement.LibraryId == libraryId)
            .Where(movement => filter.Type == null || movement.Type == filter.Type)
            .Where(movement => filter.Reason == null || movement.Reason == filter.Reason)
            .SortBy(page, Sort, "createdAt,desc")
            .Select(movement => new StockMovementSummaryResponse(
                movement.Id,
                movement.LibraryId,
                movement.Type,
                movement.Reason,
                movement.Notes,
                movement.SignedById,
                movement.SignedBy.FullName,
                movement.CreatedAt,
                movement.Lines.Count))
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<StockMovementDetailResponse> FindOneAsync(long libraryId, long movementId, CancellationToken cancellationToken)
    {
        StockMovement movement = await db.StockMovements
            .Include(movement => movement.SignedBy)
            .Include(movement => movement.Lines).ThenInclude(line => line.Copy).ThenInclude(copy => copy.Book)
            .Include(movement => movement.Lines).ThenInclude(line => line.Copy).ThenInclude(copy => copy.Shelf)
            .AsNoTracking()
            .FirstOrDefaultAsync(movement => movement.Id == movementId && movement.LibraryId == libraryId, cancellationToken)
            ?? throw new NotFoundException("Movement not found in this library");
        List<Copy> lineCopies = [.. movement.Lines.Select(line => line.Copy).OrderBy(copy => copy.BookId).ThenBy(copy => copy.Iteration)];
        Dictionary<long, CopyLabelResponse> copyLabels = await labels.LabelsOfAsync(lineCopies, cancellationToken);
        return new(
            movement.Id,
            movement.LibraryId,
            movement.Type,
            movement.Reason,
            movement.Notes,
            movement.SignedById,
            movement.SignedBy.FullName,
            movement.CreatedAt,
            [.. lineCopies.Select(copy => new StockMovementLineResponse(
                copy.Id, copy.BookId, copy.Book.Title, copy.Iteration, copy.ShelfId, copy.Shelf.Name, copy.Status, copyLabels[copy.Id]))]);
    }

    public async Task<StockEntryResponse> RegisterEntryAsync(long libraryId, StockEntryRequest request, CancellationToken cancellationToken)
    {
        MovementReason reason = request.Reason!.Value;
        if (!EntryReasons.Contains(reason))
        {
            throw new BadRequestException($"{reason} is not a valid reason for an entry");
        }
        Library library = await libraries.FindActiveAsync(libraryId, cancellationToken);
        IReadOnlyList<StockEntryItemRequest> items = request.Items!;
        await RequireUsableBooksAsync(library.InstitutionId, [.. items.Select(item => item.BookId!.Value)], cancellationToken);

        StockMovement movement = Movement(library.Id, MovementType.Entry, reason, request.Notes);
        Dictionary<long, Shelf> shelves = [];
        Dictionary<long, BookLabel?> patterns = [];
        foreach (StockEntryItemRequest item in items)
        {
            long bookId = item.BookId!.Value;
            Shelf shelf = await ShelfAsync(libraryId, item.ShelfId, shelves, cancellationToken);
            int first = await db.NextCopyNumberAsync(libraryId, bookId, cancellationToken);
            List<int> numbers = [.. Enumerable.Range(first, item.Quantity!.Value)];
            numbers.ForEach(number => movement.Lines.Add(new() { Copy = new() { LibraryId = libraryId, BookId = bookId, Shelf = shelf, Iteration = number } }));
            patterns[bookId] = item.LabelParts is null
                ? await db.BookLabels.FirstOrDefaultAsync(pattern => pattern.LibraryId == libraryId && pattern.BookId == bookId, cancellationToken)
                : await EnsurePatternAsync(library, bookId, item.LabelParts, numbers, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
        return EntryResponse(movement, copy => patterns[copy.BookId]?.TextFor(copy.Iteration));
    }

    public async Task<StockEntryResponse> RegisterRecoveryAsync(long libraryId, StockRecoveryRequest request, CancellationToken cancellationToken)
    {
        Library library = await libraries.FindActiveAsync(libraryId, cancellationToken);
        List<Copy> lost = await copies.FindInLibraryAsync(libraryId, request.CopyIds!, cancellationToken);
        if (lost.FirstOrDefault(copy => copy.Status != CopyStatus.Lost) is Copy notLost)
        {
            throw new BadRequestException($"Copy {notLost.Id} is {notLost.Status}; only lost copies are recovered");
        }
        long[] ids = [.. lost.Select(copy => copy.Id)];
        Dictionary<long, long> lossLines = (await db.StockMovements
                .Where(movement => movement.Reason == MovementReason.Loss)
                .SelectMany(movement => movement.Lines)
                .Where(line => ids.Contains(line.CopyId))
                .Select(line => new { line.CopyId, line.Id })
                .ToListAsync(cancellationToken))
            .GroupBy(line => line.CopyId)
            .ToDictionary(lines => lines.Key, lines => lines.Max(line => line.Id));

        StockMovement movement = Movement(library.Id, MovementType.Entry, MovementReason.Recovery, request.Notes);
        Dictionary<long, HashSet<int>> taken = [];
        foreach (Copy copy in lost)
        {
            long lossLine = lossLines.TryGetValue(copy.Id, out long line) ? line : throw new BadRequestException($"Copy {copy.Id} has no loss to undo");
            // The number may have gone to a new copy of the same book while this one was lost
            if (!taken.TryGetValue(copy.BookId, out HashSet<int>? numbers))
            {
                numbers = [.. await db.Copies.OnShelves()
                    .Where(other => other.LibraryId == libraryId && other.BookId == copy.BookId)
                    .Select(other => other.Iteration)
                    .ToListAsync(cancellationToken)];
                taken[copy.BookId] = numbers;
            }
            if (!numbers.Add(copy.Iteration))
            {
                copy.Iteration = numbers.Max() + 1;
                numbers.Add(copy.Iteration);
            }
            // Another copy took its label while it was lost, so the one it brings has to be replaced
            if (copy.PlacedText is string placed
                && await db.Copies.OnShelves().AnyAsync(other => other.LibraryId == libraryId && other.PlacedText == placed, cancellationToken))
            {
                copy.ClearPlaced();
            }
            copy.Status = CopyStatus.Available;
            movement.Lines.Add(new() { Copy = copy, RecoveredLineId = lossLine });
        }
        await db.SaveChangesAsync(cancellationToken);
        Dictionary<long, CopyLabelResponse> recovered = await labels.LabelsOfAsync(lost, cancellationToken);
        return EntryResponse(movement, copy => recovered[copy.Id].Text);
    }

    public async Task<StockExitResponse> RegisterExitAsync(long libraryId, StockExitRequest request, CancellationToken cancellationToken)
    {
        MovementReason reason = request.Reason!.Value;
        if (!ExitReasons.Contains(reason))
        {
            throw new BadRequestException($"{reason} is not a valid reason for an exit");
        }
        Library library = await libraries.FindActiveAsync(libraryId, cancellationToken);
        List<Copy> leaving = await copies.FindInLibraryAsync(libraryId, request.CopyIds!, cancellationToken);
        CopyStatus target = reason == MovementReason.Loss ? CopyStatus.Lost : CopyStatus.Discarded;
        StockMovement movement = Exit(library.Id, reason, target, request.Notes, leaving, new Dictionary<long, long>());
        await db.SaveChangesAsync(cancellationToken);
        return new(
            movement.Id,
            libraryId,
            reason,
            movement.Notes,
            movement.CreatedAt,
            [.. leaving.Select(copy => new StockExitCopyResponse(copy.Id, copy.BookId, copy.Iteration, target))]);
    }

    // Not saved: the loan's resolution saves it with its own changes
    internal async Task RegisterLoanExitAsync(
        long libraryId, MovementReason reason, IReadOnlyDictionary<long, long> loanLineByCopy, string? notes, CancellationToken cancellationToken)
    {
        List<Copy> leaving = await copies.FindInLibraryAsync(libraryId, [.. loanLineByCopy.Keys], cancellationToken);
        CopyStatus target = reason == MovementReason.Loss ? CopyStatus.Lost : CopyStatus.Discarded;
        Exit(libraryId, reason, target, notes, leaving, loanLineByCopy);
    }

    // The copies leave the origin and new ones, numbered there, enter the destination's default shelf
    public async Task<StockTransferResponse> RegisterTransferAsync(long libraryId, StockTransferRequest request, CancellationToken cancellationToken)
    {
        long destinationId = request.DestinationLibraryId!.Value;
        if (destinationId == libraryId)
        {
            throw new BadRequestException("A copy cannot be transferred to its own library");
        }
        await guard.RequireLibraryAsync(destinationId, cancellationToken);
        Library origin = await libraries.FindActiveAsync(libraryId, cancellationToken);
        Library destination = await libraries.FindActiveAsync(destinationId, cancellationToken);
        if (origin.InstitutionId != destination.InstitutionId)
        {
            throw new BadRequestException("Copies are only transferred within the same institution");
        }
        Shelf shelf = await ShelfAsync(destinationId, null, [], cancellationToken);

        List<Copy> originals = await copies.FindInLibraryAsync(libraryId, request.CopyIds!, cancellationToken);
        StockMovement exit = Exit(origin.Id, MovementReason.Transfer, CopyStatus.Transferred, request.Notes, originals, new Dictionary<long, long>());
        StockMovement entry = Movement(destination.Id, MovementType.Entry, MovementReason.Transfer, request.Notes);
        Dictionary<long, int> next = [];
        foreach (Copy original in originals)
        {
            int iteration = next.TryGetValue(original.BookId, out int last) ? last + 1 : await db.NextCopyNumberAsync(destinationId, original.BookId, cancellationToken);
            next[original.BookId] = iteration;
            entry.Lines.Add(new() { Copy = original.TransferTo(shelf, iteration) });
        }
        await db.SaveChangesAsync(cancellationToken);
        return new(
            exit.Id,
            entry.Id,
            destinationId,
            [.. entry.Lines.Select(line => new TransferredCopy(line.Copy.TransferredFromId!.Value, line.Copy.Id, line.Copy.BookId, line.Copy.Iteration))]);
    }

    // Shared books and the institution's own exclusive ones
    private async Task RequireUsableBooksAsync(long institutionId, long[] bookIds, CancellationToken cancellationToken)
    {
        if (bookIds.CountBy(id => id).FirstOrDefault(count => count.Value > 1) is { Value: > 1 } repeated)
        {
            throw new BadRequestException($"Book {repeated.Key} appears more than once; merge it into a single item");
        }
        HashSet<long> usable = [.. await catalog.Visible(db.Books, institutionId)
            .Where(book => bookIds.Contains(book.Id))
            .Select(book => book.Id)
            .ToListAsync(cancellationToken)];
        if (bookIds.Where(id => !usable.Contains(id)).ToArray() is [long missing, ..])
        {
            throw new NotFoundException($"Book {missing} not found");
        }
    }

    // A null shelf is the library's default one
    private async Task<Shelf> ShelfAsync(long libraryId, long? shelfId, Dictionary<long, Shelf> found, CancellationToken cancellationToken)
    {
        if (shelfId is long id && found.TryGetValue(id, out Shelf? cached))
        {
            return cached;
        }
        Shelf shelf = shelfId is long requested
            ? await db.Shelves.FirstOrDefaultAsync(shelf => shelf.Id == requested && shelf.LibraryId == libraryId, cancellationToken)
                ?? throw new BadRequestException($"Shelf {requested} does not belong to this library")
            : await db.Shelves.FirstAsync(shelf => shelf.LibraryId == libraryId && shelf.IsDefault, cancellationToken);
        found[shelf.Id] = shelf;
        return shelf;
    }

    private StockMovement Movement(long libraryId, MovementType type, MovementReason reason, string? notes)
    {
        StockMovement movement = new() { LibraryId = libraryId, Type = type, Reason = reason, SignedById = current.Id, Notes = notes };
        db.StockMovements.Add(movement);
        return movement;
    }

    // A lost copy can still be discarded once given up. A loan's exits take copies on loan instead,
    // and each line keeps the loan line behind it.
    private StockMovement Exit(
        long libraryId, MovementReason reason, CopyStatus target, string? notes, List<Copy> leaving, IReadOnlyDictionary<long, long> loanLineByCopy)
    {
        bool CanLeave(Copy copy) => loanLineByCopy.Count > 0
            ? copy.Status == CopyStatus.OnLoan
            : copy.Status == CopyStatus.Available || (copy.Status == CopyStatus.Lost && target == CopyStatus.Discarded);
        if (leaving.FirstOrDefault(copy => !CanLeave(copy)) is Copy stuck)
        {
            throw new BadRequestException($"Copy {stuck.Id} is {stuck.Status} and cannot become {target}");
        }
        StockMovement movement = Movement(libraryId, MovementType.Exit, reason, notes);
        foreach (Copy copy in leaving)
        {
            copy.Status = target;
            movement.Lines.Add(new() { Copy = copy, LoanLineId = loanLineByCopy.TryGetValue(copy.Id, out long line) ? line : null });
        }
        return movement;
    }

    // Conflicts name the book, as an entry can have several
    private async Task<BookLabel> EnsurePatternAsync(
        Library library, long bookId, IReadOnlyDictionary<LabelPart, string?> parts, List<int> numbers, CancellationToken cancellationToken)
    {
        try
        {
            return await labels.EnsurePatternAsync(library, bookId, parts, numbers, cancellationToken);
        }
        catch (ConflictException conflict)
        {
            throw new ConflictException(conflict.Code, $"Book {bookId}: {conflict.Message}", conflict.Properties);
        }
    }

    private static StockEntryResponse EntryResponse(StockMovement movement, Func<Copy, string?> labelText)
    {
        return new(
            movement.Id,
            movement.LibraryId,
            movement.Reason,
            movement.Notes,
            movement.CreatedAt,
            [.. movement.Lines.Select(line => new StockEntryCopyResponse(line.Copy.Id, line.Copy.BookId, line.Copy.Iteration, line.Copy.Shelf.Id, line.Copy.Shelf.Name, labelText(line.Copy)))]);
    }
}
