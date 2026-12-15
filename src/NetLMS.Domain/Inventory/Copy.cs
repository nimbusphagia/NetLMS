using NetLMS.Domain.Catalog;

namespace NetLMS.Domain.Inventory;

public sealed class Copy : Entity
{
    public long LibraryId { get; init; }

    public Library Library { get; private set; } = null!;

    public long BookId { get; init; }

    public Book Book { get; private set; } = null!;

    public long ShelfId { get; private set; }

    public Shelf Shelf { get; set; } = null!;

    // The copy number among its book's copies on the library's shelves
    public int Iteration { get; set; }

    public CopyStatus Status { get; set; } = CopyStatus.Available;

    public DateTimeOffset? DamagedAt { get; private set; }

    public long? DamagedById { get; private set; }

    // The copy in the origin library this one was transferred from
    public long? TransferredFromId { get; init; }

    // The label stuck on it; its state comes from comparing it with the book's pattern
    public string? PlacedText { get; private set; }

    public DateTimeOffset? PlacedAt { get; private set; }

    public long? PlacedById { get; private set; }

    public bool IsDamaged => DamagedAt is not null;

    public void MarkDamaged(DateTimeOffset at, long byId)
    {
        DamagedAt = at;
        DamagedById = byId;
    }

    public void Place(string? text, DateTimeOffset? at, long? byId)
    {
        PlacedText = text;
        PlacedAt = at;
        PlacedById = byId;
    }

    public void ClearPlaced()
    {
        Place(null, null, null);
    }

    public void Repair()
    {
        DamagedAt = null;
        DamagedById = null;
    }

    // A transferred copy arrives as it left
    public Copy TransferTo(Shelf shelf, int iteration)
    {
        return new() { LibraryId = shelf.LibraryId, BookId = BookId, Shelf = shelf, Iteration = iteration, TransferredFromId = Id, DamagedAt = DamagedAt, DamagedById = DamagedById };
    }
}
