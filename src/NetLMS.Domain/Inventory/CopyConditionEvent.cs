using NetLMS.Domain.Accounts;

namespace NetLMS.Domain.Inventory;

public sealed class CopyConditionEvent : Entity
{
    public long CopyId { get; init; }

    public CopyConditionEventType Type { get; init; }

    public long ActorId { get; init; }

    public Account Actor { get; private set; } = null!;

    public string? Reason { get; init; }
}
