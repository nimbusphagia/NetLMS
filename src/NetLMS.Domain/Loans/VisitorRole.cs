namespace NetLMS.Domain.Loans;

// The loan rules for a kind of visitor. A null institution is the organization's template, copied
// into each new institution.
public sealed class VisitorRole : Entity
{
    public long OrganizationId { get; init; }

    public long? InstitutionId { get; init; }

    public required string Name { get; set; }

    public bool RequiresGrade { get; set; }

    public int MaxDays { get; set; }

    public int MaxActiveLoans { get; set; }

    // Overdue copies in a library that block new loans there
    public int OverdueBlockThreshold { get; set; }

    // Days past the due date before a copy counts as overdue, for the block and the reputation
    public int GraceDays { get; set; }

    public VisitorRole CopyTo(long institutionId)
    {
        return new()
        {
            OrganizationId = OrganizationId,
            InstitutionId = institutionId,
            Name = Name,
            RequiresGrade = RequiresGrade,
            MaxDays = MaxDays,
            MaxActiveLoans = MaxActiveLoans,
            OverdueBlockThreshold = OverdueBlockThreshold,
            GraceDays = GraceDays,
        };
    }
}
