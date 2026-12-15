namespace NetLMS.Domain.Loans;

// Read from the VisitorStats function: one row per visitor, across the institution's libraries
public sealed class VisitorStats
{
    public long VisitorId { get; init; }

    public long InstitutionId { get; init; }

    public Reputation Reputation { get; init; }

    // Over the reputation's 12 months
    public long IncidentPoints { get; init; }

    public long OverdueLoans { get; init; }
}
