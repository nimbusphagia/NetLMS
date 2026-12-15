namespace NetLMS.Domain.Catalog;

public sealed class Subcategory : CatalogEntity
{
    public long CategoryId { get; init; }

    public required string Name { get; set; }

    // Printed on labels
    public required string Code { get; set; }
}
