namespace NetLMS.Domain.Catalog;

// A publisher's line of books, like Austral
public sealed class Collection : CatalogEntity
{
    public long PublisherId { get; init; }

    public required string Name { get; set; }

    public string? Code { get; set; }
}
