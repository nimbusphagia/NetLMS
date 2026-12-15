namespace NetLMS.Domain.Catalog;

public sealed class Author : CatalogEntity
{
    public required string FirstName { get; set; }

    public string? LastName { get; set; }
}
