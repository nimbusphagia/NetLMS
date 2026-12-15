using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

// Available counts the copies that can be lent; damaged, the ones on the shelves to repair
public sealed record CopyCount(long Total, long Available, long Damaged)
{
    public static readonly CopyCount None = new(0, 0, 0);
}

// Books counts the titles with copies on the shelves; copies, every copy among them
public sealed record StockSummary(long Books, CopyCount Copies);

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

    // Copies on the shelves by key; keys without copies are left out
    public static async Task<Dictionary<TKey, CopyCount>> CountOnShelvesByAsync<TKey>(
        this IQueryable<Copy> copies, Expression<Func<Copy, TKey>> key, CancellationToken cancellationToken) where TKey : notnull
    {
        var counts = await copies.OnShelves()
            .GroupBy(key)
            .Select(group => new
            {
                group.Key,
                Total = group.LongCount(),
                Available = group.LongCount(copy => copy.Status == CopyStatus.Available && copy.DamagedAt == null),
                Damaged = group.LongCount(copy => copy.Status == CopyStatus.Available && copy.DamagedAt != null),
            })
            .ToListAsync(cancellationToken);
        return counts.ToDictionary(count => count.Key, count => new CopyCount(count.Total, count.Available, count.Damaged));
    }

    public static async Task<CopyCount> CountOnShelvesAsync(this IQueryable<Copy> copies, CancellationToken cancellationToken)
    {
        return (await copies.CountOnShelvesByAsync(_ => true, cancellationToken)).GetValueOrDefault(true, CopyCount.None);
    }
}
