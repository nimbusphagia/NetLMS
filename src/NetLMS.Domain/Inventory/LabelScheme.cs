namespace NetLMS.Domain.Inventory;

// Templates have no organization and are read-only; admins copy them into schemes of their own
public sealed class LabelScheme : Entity
{
    public const string DefaultTemplate = "Spring";

    public long? OrganizationId { get; init; }

    public required string Name { get; set; }

    public required LabelLayout Layout { get; set; }

    public bool IsTemplate => OrganizationId is null;
}
