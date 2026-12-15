using NetLMS.Domain.Accounts;

namespace NetLMS.Domain.Inventory;

// A signed entry or exit of copies; never changed once registered
public sealed class StockMovement : Entity
{
    public long LibraryId { get; init; }

    public MovementType Type { get; init; }

    public MovementReason Reason { get; init; }

    public long SignedById { get; init; }

    public Account SignedBy { get; private set; } = null!;

    public string? Notes { get; init; }

    public List<StockMovementLine> Lines { get; } = [];
}
