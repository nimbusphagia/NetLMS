namespace NetLMS.Domain.Inventory;

// A room of an institution with its own shelves and stock
public sealed class Library : Entity
{
    public long InstitutionId { get; init; }

    public required string Name { get; set; }

    // Stock only enters, leaves or moves through active libraries
    public bool Active { get; set; } = true;

    public long LabelSchemeId { get; set; }

    public LabelScheme LabelScheme { get; private set; } = null!;
}
