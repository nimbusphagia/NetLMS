using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

internal sealed class InventoryApi(LibraryService libraries, CopyService copies, StockMovementService movements) : IInventoryApi
{
    public async Task ReserveForLoanAsync(long libraryId, IReadOnlyList<long> copyIds, bool allowDamaged, CancellationToken cancellationToken)
    {
        await libraries.FindActiveAsync(libraryId, cancellationToken);
        List<Copy> lent = await copies.FindInLibraryAsync(libraryId, copyIds, cancellationToken);
        foreach (Copy copy in lent)
        {
            if (copy.Status != CopyStatus.Available)
            {
                throw new BadRequestException($"Copy {copy.Id} is {copy.Status} and cannot be loaned");
            }
            if (copy.IsDamaged && !allowDamaged)
            {
                throw new ForbiddenException(ErrorCodes.Requires("Librarian"), $"Copy {copy.Id} is damaged; ask a librarian to lend it");
            }
        }
        lent.ForEach(copy => copy.Status = CopyStatus.OnLoan);
    }

    public async Task ReleaseFromLoanAsync(long libraryId, IReadOnlyList<long> copyIds, bool damaged, string? notes, CancellationToken cancellationToken)
    {
        foreach (Copy copy in await copies.FindInLibraryAsync(libraryId, copyIds, cancellationToken))
        {
            if (copy.Status != CopyStatus.OnLoan)
            {
                throw new BadRequestException($"Copy {copy.Id} is {copy.Status} and is not on loan");
            }
            copy.Status = CopyStatus.Available;
            if (damaged && !copy.IsDamaged)
            {
                copies.MarkDamaged(copy, notes);
            }
        }
    }

    public Task RegisterLoanExitAsync(
        long libraryId, MovementReason reason, IReadOnlyDictionary<long, long> loanLineByCopy, string? notes, CancellationToken cancellationToken)
    {
        return movements.RegisterLoanExitAsync(libraryId, reason, loanLineByCopy, notes, cancellationToken);
    }
}
