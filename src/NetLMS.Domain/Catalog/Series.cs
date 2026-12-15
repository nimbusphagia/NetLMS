namespace NetLMS.Domain.Catalog;

// An author's saga, like Harry Potter
public sealed class Series : CatalogEntity
{
    public long AuthorId { get; init; }

    public required string Name { get; set; }
}
