namespace NetLMS.Domain.Catalog;

// References are set through their ids and the navigations only read: the keys of the collection,
// series and subcategory share a column with those of the publisher, author and category
public sealed class Book : CatalogEntity
{
    public required string Title { get; set; }

    public string? Description { get; set; }

    // The first writer, kept as a column so series and labels can reference it
    public long? AuthorId { get; set; }

    public Author? Author { get; private set; }

    public List<BookContributor> Contributors { get; } = [];

    public long? PublisherId { get; set; }

    public Publisher? Publisher { get; private set; }

    // Of the book's publisher
    public long? CollectionId { get; set; }

    public Collection? Collection { get; private set; }

    public int? CollectionVolume { get; set; }

    // Of the book's first writer
    public long? SeriesId { get; set; }

    public Series? Series { get; private set; }

    public int? SeriesVolume { get; set; }

    public long? CategoryId { get; set; }

    public Category? Category { get; private set; }

    // Of the book's category
    public long? SubcategoryId { get; set; }

    public Subcategory? Subcategory { get; private set; }

    // ISO 3166 alpha-2
    public string? Country { get; set; }

    public int? PublicationYear { get; set; }

    public int? PageCount { get; set; }

    public string? Isbn { get; set; }

    // Full notation, e.g. 863.64
    public string? DeweyNumber { get; set; }

    public List<Tag> Tags { get; } = [];

    public bool Active { get; set; } = true;
}
