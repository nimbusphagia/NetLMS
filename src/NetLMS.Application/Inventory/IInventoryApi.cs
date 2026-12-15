using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

// What other modules may change in this one. Unless told otherwise, nothing is saved here: the
// caller saves these changes together with its own.
public interface IInventoryApi
{
    // By copy id: the label stuck on the copy or, without one, the one it should show. Copies
    // without either are left out.
    Task<Dictionary<long, string>> GetLabelTextsAsync(IReadOnlyCollection<long> copyIds, CancellationToken cancellationToken);

    // Catalog data the books' labels derive from changed and was saved. Saves the labels that follow
    // it, so the caller holds a transaction.
    Task RecomposeBooksAsync(IReadOnlyCollection<long> bookIds, CancellationToken cancellationToken);

    // Damaged copies are only lent when allowDamaged is set
    Task ReserveForLoanAsync(long libraryId, IReadOnlyList<long> copyIds, bool allowDamaged, CancellationToken cancellationToken);

    // Damaged returns are marked damaged, with the notes as the reason
    Task ReleaseFromLoanAsync(long libraryId, IReadOnlyList<long> copyIds, bool damaged, string? notes, CancellationToken cancellationToken);

    // Keys are copy ids, values the loan lines whose outcome takes the copies out of stock
    Task RegisterLoanExitAsync(
        long libraryId, MovementReason reason, IReadOnlyDictionary<long, long> loanLineByCopy, string? notes, CancellationToken cancellationToken);
}
