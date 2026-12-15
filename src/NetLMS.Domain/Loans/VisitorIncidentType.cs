namespace NetLMS.Domain.Loans;

// Infractions outside the loan outcomes, weighed on the visitor's reputation
public sealed class VisitorIncidentType : Entity
{
    public long InstitutionId { get; init; }

    public required string Name { get; set; }

    // Reputation points; a late return is 1, damage 2 and a loss 4
    public int Weight { get; set; }

    // Counts like a loss towards AT_RISK
    public bool Serious { get; set; }

    // Inactive types keep their incidents but cannot be used for new ones
    public bool Active { get; set; } = true;
}
