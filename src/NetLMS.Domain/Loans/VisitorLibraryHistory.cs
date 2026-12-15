using NetLMS.Domain.Inventory;

namespace NetLMS.Domain.Loans;

// Read from the VisitorHistoryByLibrary function: the reputation's 12 months in one library. Each
// resolved line falls in one category; a null library holds the incidents of the whole institution.
public sealed class VisitorLibraryHistory
{
    public long VisitorId { get; init; }

    public long InstitutionId { get; init; }

    public long? LibraryId { get; init; }

    public Library? Library { get; init; }

    public long Resolved { get; init; }

    public long Late { get; init; }

    public long Damaged { get; init; }

    public long Lost { get; init; }

    public long IncidentPoints { get; init; }

    public long SeriousIncidents { get; init; }
}
