using NetLMS.Domain.Accounts;
using NetLMS.Domain.Catalog;

namespace NetLMS.Domain.Inventory;

public sealed class BookLabelRevision : Entity
{
    public long BookLabelId { get; private set; }

    public BookLabel BookLabel { get; init; } = null!;

    public int RevisionNumber { get; init; }

    public long SchemeId { get; init; }

    public required IReadOnlyDictionary<LabelPart, LabelValue> Parts { get; init; }

    public required string Code { get; init; }

    public long ChangedById { get; init; }

    public Account ChangedBy { get; private set; } = null!;

    public string? ChangeReason { get; init; }
}
