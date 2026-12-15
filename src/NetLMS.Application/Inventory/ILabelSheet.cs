namespace NetLMS.Application.Inventory;

public sealed record LabelSheetEntry(long CopyId, IReadOnlyList<string> Lines);

// The printable sheet; the PDF library stays in Infrastructure
public interface ILabelSheet
{
    // The footer gets the page number after it
    byte[] Render(IReadOnlyList<LabelSheetEntry> entries, string footer);
}
