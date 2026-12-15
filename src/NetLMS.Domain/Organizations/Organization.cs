namespace NetLMS.Domain.Organizations;

// One owner's isolated network of institutions
public sealed class Organization : Entity
{
    public required string Name { get; set; }
}
