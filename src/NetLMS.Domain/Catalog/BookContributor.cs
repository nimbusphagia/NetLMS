namespace NetLMS.Domain.Catalog;

// Position orders the contributors for display, across roles
public sealed class BookContributor
{
    public int Position { get; init; }

    public long AuthorId { get; init; }

    public Author Author { get; private set; } = null!;

    public ContributorRole Role { get; init; }
}
