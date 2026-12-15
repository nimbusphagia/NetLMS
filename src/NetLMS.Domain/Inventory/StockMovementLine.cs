namespace NetLMS.Domain.Inventory;

public sealed class StockMovementLine : Entity
{
    public long MovementId { get; private set; }

    public StockMovement Movement { get; private set; } = null!;

    public long CopyId { get; private set; }

    public Copy Copy { get; init; } = null!;

    // The LOSS exit line a RECOVERY entry undoes
    public long? RecoveredLineId { get; init; }
}
