using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

// A copy changed by two requests at once fails on its RowVersion instead of being overwritten
public sealed class CopyService(IAppDbContext db, ICurrentAccount current, TimeProvider time, ShelfService shelves, LabelService labels)
{
    private static readonly SortFields<Copy> Sort = new SortFields<Copy>()
        .Add("id", copy => copy.Id)
        .Add("iteration", copy => copy.Iteration)
        .Add("book.id", copy => copy.BookId)
        .Add("book.title", copy => copy.Book.Title)
        .Add("createdAt", copy => copy.CreatedAt);

    public async Task<PagedResponse<CopyResponse>> FindAllAsync(long libraryId, CopyFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        IQueryable<Copy> copies = db.Copies.Where(copy => copy.LibraryId == libraryId).WithStatus(filter.Status);
        if (filter.BookId is not null)
        {
            copies = copies.Where(copy => copy.BookId == filter.BookId);
        }
        if (filter.ShelfId is not null)
        {
            copies = copies.Where(copy => copy.ShelfId == filter.ShelfId);
        }
        if (filter.Q is string q)
        {
            copies = copies.Where(copy => copy.Book.Title.Contains(q) || copy.PlacedText!.Contains(q));
        }
        if (filter.LabelState is { Length: > 0 } states)
        {
            IQueryable<long> matching = db.Copies.WithPattern(db).InLabelState(states).Select(found => found.Copy.Id);
            copies = copies.Where(copy => matching.Contains(copy.Id));
        }
        PagedResponse<Copy> found = await copies.WithDetail().SortBy(page, Sort, "book.id", "iteration").ToPageAsync(page, cancellationToken);
        return await labels.ToResponsesAsync(found, cancellationToken);
    }

    // The whole library's copies by label state, each counted like the list filtered by it
    public async Task<LabelCountResponse> SummarizeLabelsAsync(long libraryId, CancellationToken cancellationToken)
    {
        IQueryable<PatternedCopy> copies = db.Copies.Where(copy => copy.LibraryId == libraryId).OnShelves().WithPattern(db);
        return new(
            await copies.InLabelState([LabelState.NoPattern]).LongCountAsync(cancellationToken),
            await copies.InLabelState([LabelState.Unlabelled]).LongCountAsync(cancellationToken),
            await copies.InLabelState([LabelState.Labelled]).LongCountAsync(cancellationToken),
            await copies.InLabelState([LabelState.Outdated]).LongCountAsync(cancellationToken));
    }

    public async Task<CopyResponse> FindOneAsync(long libraryId, long copyId, CancellationToken cancellationToken)
    {
        return (await labels.ToResponsesAsync(await FindInLibraryAsync(libraryId, [copyId], cancellationToken), cancellationToken))[0];
    }

    // A book without copies in the library counts zero
    public Task<CopyCount> CountBookAsync(long libraryId, long bookId, CancellationToken cancellationToken)
    {
        return db.Copies.Where(copy => copy.LibraryId == libraryId && copy.BookId == bookId).CountOnShelvesAsync(db, cancellationToken);
    }

    public async Task<List<CopyResponse>> MoveAsync(long libraryId, CopyMoveRequest request, CancellationToken cancellationToken)
    {
        Shelf shelf = await shelves.FindAsync(libraryId, request.ShelfId!.Value, cancellationToken);
        List<Copy> copies = await FindInLibraryAsync(libraryId, request.CopyIds!, cancellationToken);
        foreach (Copy copy in copies)
        {
            RequireAvailable(copy, "can be moved");
            copy.Shelf = shelf;
        }
        await db.SaveChangesAsync(cancellationToken);
        return await labels.ToResponsesAsync(copies, cancellationToken);
    }

    public async Task<CopyResponse> DamageAsync(long libraryId, long copyId, string reason, CancellationToken cancellationToken)
    {
        Copy copy = (await FindInLibraryAsync(libraryId, [copyId], cancellationToken))[0];
        RequireAvailable(copy, "can change");
        if (copy.IsDamaged)
        {
            throw new ConflictException("This copy is already damaged");
        }
        MarkDamaged(copy, reason);
        await db.SaveChangesAsync(cancellationToken);
        return (await labels.ToResponsesAsync([copy], cancellationToken))[0];
    }

    public async Task<CopyResponse> RepairAsync(long libraryId, long copyId, string reason, CancellationToken cancellationToken)
    {
        Copy copy = (await FindInLibraryAsync(libraryId, [copyId], cancellationToken))[0];
        RequireAvailable(copy, "can change");
        if (!copy.IsDamaged)
        {
            throw new ConflictException("This copy is not damaged");
        }
        copy.Repair();
        Record(copy, CopyConditionEventType.Repaired, reason);
        await db.SaveChangesAsync(cancellationToken);
        return (await labels.ToResponsesAsync([copy], cancellationToken))[0];
    }

    public async Task<List<CopyConditionEventResponse>> ConditionHistoryAsync(long libraryId, long copyId, CancellationToken cancellationToken)
    {
        await FindInLibraryAsync(libraryId, [copyId], cancellationToken);
        return await db.CopyConditionEvents
            .Where(conditionEvent => conditionEvent.CopyId == copyId)
            .OrderByDescending(conditionEvent => conditionEvent.Id)
            .Select(conditionEvent => new CopyConditionEventResponse(
                conditionEvent.Id, conditionEvent.Type, conditionEvent.Reason, conditionEvent.ActorId, conditionEvent.Actor.FullName, conditionEvent.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    internal void MarkDamaged(Copy copy, string? reason)
    {
        copy.MarkDamaged(time.GetUtcNow(), current.Id);
        Record(copy, CopyConditionEventType.Damaged, reason);
    }

    // In request order, with their book and shelf
    internal async Task<List<Copy>> FindInLibraryAsync(long libraryId, IReadOnlyList<long> copyIds, CancellationToken cancellationToken)
    {
        if (copyIds.CountBy(id => id).FirstOrDefault(count => count.Value > 1) is { Value: > 1 } repeated)
        {
            throw new BadRequestException($"Copy {repeated.Key} appears more than once");
        }
        Dictionary<long, Copy> found = await db.Copies.WithDetail()
            .Where(copy => copyIds.Contains(copy.Id) && copy.LibraryId == libraryId)
            .ToDictionaryAsync(copy => copy.Id, cancellationToken);
        return [.. copyIds.Select(id => found.GetValueOrDefault(id) ?? throw new NotFoundException($"Copy {id} not found in this library"))];
    }

    private static void RequireAvailable(Copy copy, string action)
    {
        if (copy.Status != CopyStatus.Available)
        {
            throw new BadRequestException($"Copy {copy.Id} is {copy.Status}; only available copies {action}");
        }
    }

    private void Record(Copy copy, CopyConditionEventType type, string? reason)
    {
        db.CopyConditionEvents.Add(new() { CopyId = copy.Id, Type = type, ActorId = current.Id, Reason = reason });
    }
}
