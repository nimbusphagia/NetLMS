using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

// Available counts the copies that can be lent; damaged, the ones on the shelves to repair;
// outdatedLabels, the ones whose stuck label no longer matches their book's pattern
public sealed record CopyCount(long Total, long Available, long Damaged, long OutdatedLabels)
{
    public static readonly CopyCount None = new(0, 0, 0, 0);
}

// Books counts the titles with copies on the shelves; copies, every copy among them
public sealed record StockSummary(long Books, CopyCount Copies);

// A copy with its book's pattern in its library, if it has one
public sealed class PatternedCopy
{
    public required Copy Copy { get; init; }

    public BookLabel? Pattern { get; init; }
}

// Shelves, the catalog and a book's stock count with these same rules, so their figures match
public static class CopyCounting
{
    public static IQueryable<Copy> OnShelves(this IQueryable<Copy> copies)
    {
        return copies.Where(copy => copy.Status == CopyStatus.Available || copy.Status == CopyStatus.OnLoan);
    }

    // A null library means any library of the institution
    public static IQueryable<Copy> InInstitution(this IQueryable<Copy> copies, long institutionId, long? libraryId)
    {
        return copies.Where(copy => copy.Library.InstitutionId == institutionId && (libraryId == null || copy.LibraryId == libraryId));
    }

    public static IQueryable<PatternedCopy> WithPattern(this IQueryable<Copy> copies, IAppDbContext db)
    {
        return copies.LeftJoin(
            db.BookLabels,
            copy => new { copy.LibraryId, copy.BookId },
            pattern => new { pattern.LibraryId, pattern.BookId },
            (copy, pattern) => new PatternedCopy { Copy = copy, Pattern = pattern });
    }

    // Derived like the copies' label responses: the stuck text against what the pattern's template
    // gives for the copy's number, compared exactly although the column ignores case and accents
    public static IQueryable<PatternedCopy> InLabelState(this IQueryable<PatternedCopy> copies, IReadOnlyCollection<LabelState> states)
    {
        bool noPattern = states.Contains(LabelState.NoPattern);
        bool unlabelled = states.Contains(LabelState.Unlabelled);
        bool labelled = states.Contains(LabelState.Labelled);
        bool outdated = states.Contains(LabelState.Outdated);
        return copies.Where(found =>
            (noPattern && found.Pattern == null)
            || (unlabelled && found.Pattern != null && found.Copy.PlacedText == null)
            || (labelled && found.Pattern != null && found.Copy.PlacedText != null
                && EF.Functions.Collate(found.Copy.PlacedText, Exact) == found.Pattern.TextTemplate.Replace(LabelText.CopyNumberMark, found.Copy.Iteration.ToString()))
            || (outdated && found.Pattern != null && found.Copy.PlacedText != null
                && EF.Functions.Collate(found.Copy.PlacedText, Exact) != found.Pattern.TextTemplate.Replace(LabelText.CopyNumberMark, found.Copy.Iteration.ToString())));
    }

    // Copies on the shelves by key; keys without copies are left out
    public static async Task<Dictionary<TKey, CopyCount>> CountOnShelvesByAsync<TKey>(
        this IQueryable<Copy> copies, IAppDbContext db, Expression<Func<PatternedCopy, TKey>> key, CancellationToken cancellationToken) where TKey : notnull
    {
        var counts = await copies.OnShelves()
            .WithPattern(db)
            .GroupBy(key)
            .Select(group => new
            {
                group.Key,
                Total = group.LongCount(),
                Available = group.LongCount(found => found.Copy.Status == CopyStatus.Available && found.Copy.DamagedAt == null),
                Damaged = group.LongCount(found => found.Copy.Status == CopyStatus.Available && found.Copy.DamagedAt != null),
                Outdated = group.LongCount(found => found.Pattern != null && found.Copy.PlacedText != null
                    && EF.Functions.Collate(found.Copy.PlacedText, Exact) != found.Pattern.TextTemplate.Replace(LabelText.CopyNumberMark, found.Copy.Iteration.ToString())),
            })
            .ToListAsync(cancellationToken);
        return counts.ToDictionary(count => count.Key, count => new CopyCount(count.Total, count.Available, count.Damaged, count.Outdated));
    }

    public static async Task<CopyCount> CountOnShelvesAsync(this IQueryable<Copy> copies, IAppDbContext db, CancellationToken cancellationToken)
    {
        return (await copies.CountOnShelvesByAsync(db, _ => true, cancellationToken)).GetValueOrDefault(true, CopyCount.None);
    }

    // The number the book's next copy in the library takes
    public static async Task<int> NextCopyNumberAsync(this IAppDbContext db, long libraryId, long bookId, CancellationToken cancellationToken)
    {
        int? last = await db.Copies.OnShelves()
            .Where(copy => copy.LibraryId == libraryId && copy.BookId == bookId)
            .MaxAsync(copy => (int?)copy.Iteration, cancellationToken);
        return (last ?? 0) + 1;
    }

    private const string Exact = "Latin1_General_100_BIN2";
}
