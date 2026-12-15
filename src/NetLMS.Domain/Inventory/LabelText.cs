using NetLMS.Domain.Catalog;

namespace NetLMS.Domain.Inventory;

public static class LabelText
{
    // Stands for the copy number in a pattern's template; a control character no label shows
    public const string CopyNumberMark = "\u001F";

    // Lines joined with " / ". A null copy number leaves it out, which gives the code a book's copies share.
    public static string Compose(LabelLayout layout, IReadOnlyDictionary<LabelPart, LabelValue> parts, int? copyNumber)
    {
        return string.Join(" / ", Lines(layout, parts, copyNumber?.ToString()));
    }

    // The text with the mark for the copy number, so the database can compose any copy's text by replacing it
    public static string Template(LabelLayout layout, IReadOnlyDictionary<LabelPart, LabelValue> parts)
    {
        return string.Join(" / ", Lines(layout, parts, CopyNumberMark));
    }

    // Parts without a value and lines left empty are skipped; a sheet prints one line per row
    public static List<string> Lines(LabelLayout layout, IReadOnlyDictionary<LabelPart, LabelValue> parts, string? copyNumber)
    {
        List<string> lines = [];
        foreach (LabelLine line in layout.Lines)
        {
            string[] pieces = [.. line.Parts
                .Select(rule => (rule.Prefix, Value: rule.Part == LabelPart.CopyNumber ? copyNumber : parts.GetValueOrDefault(rule.Part)?.Value))
                .Where(piece => piece.Value is not null)
                .Select(piece => piece.Prefix + piece.Value)];
            if (pieces.Length > 0)
            {
                lines.Add(string.Join(line.Separator, pieces));
            }
        }
        return lines;
    }
}
