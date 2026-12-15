using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

public sealed class ShelfService(IAppDbContext db, LibraryService libraries, LabelService labels)
{
    public async Task<List<ShelfResponse>> FindAllAsync(long libraryId, CancellationToken cancellationToken)
    {
        Dictionary<long, CopyCount> counts = await db.Copies.Where(copy => copy.LibraryId == libraryId).CountOnShelvesByAsync(db, found => found.Copy.ShelfId, cancellationToken);
        List<Shelf> shelves = await db.Shelves
            .Where(shelf => shelf.LibraryId == libraryId)
            .OrderByDescending(shelf => shelf.IsDefault)
            .ThenBy(shelf => shelf.Name)
            .ToListAsync(cancellationToken);
        return [.. shelves.Select(shelf => shelf.ToResponse(counts.GetValueOrDefault(shelf.Id, CopyCount.None)))];
    }

    public async Task<ShelfResponse> FindOneAsync(long libraryId, long shelfId, CancellationToken cancellationToken)
    {
        return await ToResponseAsync(await FindAsync(libraryId, shelfId, cancellationToken), cancellationToken);
    }

    public async Task<ShelfResponse> CreateAsync(long libraryId, ShelfRequest request, CancellationToken cancellationToken)
    {
        Library library = await libraries.FindActiveAsync(libraryId, cancellationToken);
        Shelf shelf = new() { Library = library, Name = request.Name!, Description = request.Description };
        await RequireNameAvailableAsync(libraryId, shelf, cancellationToken);
        db.Shelves.Add(shelf);
        await db.SaveChangesAsync(cancellationToken);
        return shelf.ToResponse(CopyCount.None);
    }

    public async Task<ShelfResponse> EditAsync(long libraryId, long shelfId, ShelfRequest request, CancellationToken cancellationToken)
    {
        Shelf shelf = await FindAsync(libraryId, shelfId, cancellationToken);
        shelf.Name = request.Name!;
        shelf.Description = request.Description;
        await RequireNameAvailableAsync(libraryId, shelf, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(shelf, cancellationToken);
    }

    // Two saves: the index allowing one default per library is checked statement by statement
    public async Task<ShelfResponse> MakeDefaultAsync(long libraryId, long shelfId, CancellationToken cancellationToken)
    {
        Shelf shelf = await FindAsync(libraryId, shelfId, cancellationToken);
        if (!shelf.IsDefault)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            foreach (Shelf current in await db.Shelves.Where(other => other.LibraryId == libraryId && other.IsDefault).ToListAsync(cancellationToken))
            {
                current.IsDefault = false;
            }
            await db.SaveChangesAsync(cancellationToken);
            shelf.IsDefault = true;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        return await ToResponseAsync(shelf, cancellationToken);
    }

    public async Task DeleteAsync(long libraryId, long shelfId, CancellationToken cancellationToken)
    {
        Shelf shelf = await FindAsync(libraryId, shelfId, cancellationToken);
        if (shelf.IsDefault)
        {
            throw new ConflictException("The default shelf cannot be deleted; set another default first");
        }
        if (await db.Copies.AnyAsync(copy => copy.ShelfId == shelfId, cancellationToken))
        {
            throw new ConflictException("Shelf has copies and cannot be deleted");
        }
        db.Shelves.Remove(shelf);
        await db.SaveChangesAsync(cancellationToken);
    }

    // In label order, as they stand on the shelf, whatever the requested sort; copies of books
    // without a pattern go last
    public async Task<PagedResponse<CopyResponse>> FindCopiesAsync(
        long libraryId, long shelfId, ShelfCopyFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        await FindAsync(libraryId, shelfId, cancellationToken);
        IQueryable<Copy> copies = db.Copies.Where(copy => copy.ShelfId == shelfId).WithStatus(filter.Status);
        if (filter.Damaged == true)
        {
            copies = copies.Where(copy => copy.DamagedAt != null);
        }
        if (filter.Q is string q)
        {
            copies = copies.Where(copy => copy.Book.Title.Contains(q) || copy.PlacedText!.Contains(q));
        }
        PagedResponse<Copy> found = await copies.WithPattern(db)
            .OrderBy(found => found.Pattern == null)
            .ThenBy(found => found.Pattern!.Code)
            .ThenBy(found => found.Copy.Book.Title)
            .ThenBy(found => found.Copy.Iteration)
            .Select(found => found.Copy)
            .WithDetail()
            .ToPageAsync(page, cancellationToken);
        return await labels.ToResponsesAsync(found, cancellationToken);
    }

    internal async Task<Shelf> FindAsync(long libraryId, long shelfId, CancellationToken cancellationToken)
    {
        return await db.Shelves.FirstOrDefaultAsync(shelf => shelf.Id == shelfId && shelf.LibraryId == libraryId, cancellationToken)
            ?? throw new NotFoundException("Shelf not found in this library");
    }

    private async Task<ShelfResponse> ToResponseAsync(Shelf shelf, CancellationToken cancellationToken)
    {
        return shelf.ToResponse(await db.Copies.Where(copy => copy.ShelfId == shelf.Id).CountOnShelvesAsync(db, cancellationToken));
    }

    private async Task RequireNameAvailableAsync(long libraryId, Shelf shelf, CancellationToken cancellationToken)
    {
        if (await db.Shelves.AnyAsync(other => other.LibraryId == libraryId && other.Name == shelf.Name && other.Id != shelf.Id, cancellationToken))
        {
            throw new ConflictException("Shelf name already exists in this library");
        }
    }
}
