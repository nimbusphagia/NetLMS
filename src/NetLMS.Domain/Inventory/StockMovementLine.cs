namespace NetLMS.Domain.Inventory;

public sealed class StockMovementLine : Entity
{
    public long MovementId { get; private set; }

    public StockMovement Movement { get; private set; } = null!;

    public long CopyId { get; private set; }

    public Copy Copy { get; init; } = null!;

    // The loan line whose outcome caused this exit; such exits count as returns, not as exits
    public long? LoanLineId { get; init; }

    // The LOSS exit line a RECOVERY entry undoes
    public long? RecoveredLineId { get; init; }
}
