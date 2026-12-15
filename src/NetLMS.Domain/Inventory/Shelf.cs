namespace NetLMS.Domain.Inventory;

public sealed class Shelf : Entity
{
    public long LibraryId { get; private set; }

    public Library Library { get; init; } = null!;

    public required string Name { get; set; }

    public string? Description { get; set; }

    // Where entries and transfers put copies that name no shelf; one per library
    public bool IsDefault { get; set; }
}
