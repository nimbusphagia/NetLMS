namespace NetLMS.Domain.Catalog;

// A catalog row of one organization. A null institution is the shared catalog; otherwise the row is
// exclusive to that institution, and stays so.
public abstract class CatalogEntity : Entity
{
    public long OrganizationId { get; init; }

    public long? InstitutionId { get; init; }
}
