using NetLMS.Domain.Catalog;

namespace NetLMS.Domain.Inventory;

// A book's label pattern in a library; each copy prints it with its own number, so changing it
// never touches copies
public sealed class BookLabel : Entity
{
    public long LibraryId { get; init; }

    public Library Library { get; private set; } = null!;

    public long BookId { get; init; }

    public Book Book { get; private set; } = null!;

    public long SchemeId { get; private set; }

    // The scheme's layout when the pattern was last built; the scheme may have changed since
    public LabelLayout Layout { get; private set; } = null!;

    // Every part of the scheme that has a value, except the copy number
    public IReadOnlyDictionary<LabelPart, LabelValue> Parts { get; private set; } = null!;

    // The text without the copy number; two books of a library never share it
    public string Code { get; private set; } = null!;

    // Kept with the parts so copies can be filtered by their label state in the database
    public string TextTemplate { get; private set; } = null!;

    public int Revision { get; set; } = 1;

    // It could not follow a catalog or scheme change by itself and waits for a refresh
    public bool Outdated { get; set; }

    public void SetParts(LabelScheme scheme, IReadOnlyDictionary<LabelPart, LabelValue> parts)
    {
        SchemeId = scheme.Id;
        Layout = scheme.Layout;
        Parts = parts;
        Code = LabelText.Compose(scheme.Layout, parts, null);
        TextTemplate = LabelText.Template(scheme.Layout, parts);
    }

    public bool Follows(LabelScheme scheme, IReadOnlyDictionary<LabelPart, LabelValue> parts)
    {
        return SchemeId == scheme.Id && Layout == scheme.Layout && SameParts(Parts, parts);
    }

    public string TextFor(int copyNumber)
    {
        return LabelText.Compose(Layout, Parts, copyNumber);
    }

    public List<string> LinesFor(int copyNumber)
    {
        return LabelText.Lines(Layout, Parts, copyNumber.ToString());
    }

    private static bool SameParts(IReadOnlyDictionary<LabelPart, LabelValue> a, IReadOnlyDictionary<LabelPart, LabelValue> b)
    {
        return a.Count == b.Count && a.All(part => b.GetValueOrDefault(part.Key) == part.Value);
    }
}
