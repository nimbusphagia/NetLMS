namespace NetLMS.Domain.Organizations;

// A school, say: its libraries share staff and visitors
public sealed class Institution : Entity
{
    public long OrganizationId { get; init; }

    public required string Name { get; set; }

    // IANA id; loan due dates end at midnight in this zone
    public required string TimeZone { get; set; }

    public bool Active { get; set; } = true;
}
