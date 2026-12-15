using NetLMS.Domain.Accounts;
using NetLMS.Domain.Inventory;

namespace NetLMS.Domain.Loans;

public sealed class VisitorIncident : Entity
{
    public long InstitutionId { get; init; }

    public long VisitorId { get; init; }

    public long TypeId { get; private set; }

    public VisitorIncidentType Type { get; init; } = null!;

    public long? LoanLineId { get; private set; }

    public LoanLine? LoanLine { get; init; }

    // Where it happened; null counts for the whole institution
    public long? LibraryId { get; private set; }

    public Library? Library { get; init; }

    public long RecordedById { get; private set; }

    public Account RecordedBy { get; init; } = null!;

    public string? Notes { get; init; }
}
