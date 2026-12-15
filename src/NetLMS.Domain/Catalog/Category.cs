namespace NetLMS.Domain.Catalog;

public sealed class Category : CatalogEntity
{
    public required string Name { get; set; }

    // Printed on labels
    public required string Code { get; set; }
}
