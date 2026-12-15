using NetLMS.Domain.Catalog;

namespace NetLMS.Domain.Inventory;

// Lines of a label, top to bottom. Compared by value, so a pattern can tell its scheme changed.
public sealed record LabelLayout(IReadOnlyList<LabelLine> Lines)
{
    public IEnumerable<PartRule> Rules()
    {
        return Lines.SelectMany(line => line.Parts);
    }

    public bool Equals(LabelLayout? other)
    {
        return other is not null && Lines.SequenceEqual(other.Lines);
    }

    public override int GetHashCode()
    {
        return Lines.Count;
    }
}

public sealed record LabelLine(string? Separator, IReadOnlyList<PartRule> Parts)
{
    public string Separator { get; } = Separator ?? "";

    public bool Equals(LabelLine? other)
    {
        return other is not null && Separator == other.Separator && Parts.SequenceEqual(other.Parts);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Separator, Parts.Count);
    }
}

public sealed record PartRule(LabelPart Part, bool Required, bool Editable, string? Prefix = null)
{
    public string? Prefix { get; } = string.IsNullOrWhiteSpace(Prefix) ? null : Prefix.Trim();
}
