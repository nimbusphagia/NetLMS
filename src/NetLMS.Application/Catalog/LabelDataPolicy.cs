using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Inventory;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Catalog;

// Keeps catalog data that stuck labels derive from stable, and tells labels when it changes
public sealed class LabelDataPolicy(IAppDbContext db, CatalogAccess access, IInventoryApi inventory)
{
    // Admins may change it anyway: their change recomposes the labels, which may end outdated
    public async Task RequireUnlockedAsync(IReadOnlyCollection<long> bookIds, IReadOnlyCollection<LabelPart> changed, CancellationToken cancellationToken)
    {
        if (changed.Count == 0 || bookIds.Count == 0 || access.IsAdmin)
        {
            return;
        }
        IQueryable<Copy> placed = db.Copies.OnShelves().Where(copy => copy.PlacedText != null);
        List<IReadOnlyDictionary<LabelPart, LabelValue>> stuck = await db.BookLabels
            .Where(pattern => bookIds.Contains(pattern.BookId) && placed.Any(copy => copy.LibraryId == pattern.LibraryId && copy.BookId == pattern.BookId))
            .Select(pattern => pattern.Parts)
            .ToListAsync(cancellationToken);
        LabelPart[] locked = [.. changed.Where(part => stuck.Any(parts => parts.GetValueOrDefault(part)?.Origin == LabelOrigin.Derived))];
        if (locked.Length > 0)
        {
            throw new ConflictException(
                ErrorCodes.LabelDataLocked, $"Labels stuck on copies take {string.Join(", ", locked)} from this data; ask an admin to change it");
        }
    }

    // Saves the change, then recomposes the books' labels from the saved data
    public async Task SaveAsync(IReadOnlyCollection<long> changedBookIds, CancellationToken cancellationToken)
    {
        if (changedBookIds.Count == 0)
        {
            await db.SaveChangesAsync(cancellationToken);
            return;
        }
        await db.InTransactionAsync(commit: true, async () =>
        {
            await db.SaveChangesAsync(cancellationToken);
            await inventory.RecomposeBooksAsync(changedBookIds, cancellationToken);
            return true;
        }, cancellationToken);
    }
}
