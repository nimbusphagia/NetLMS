using NetLMS.Application.Inventory;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NetLMS.Infrastructure.Pdf;

// A4 sheet of 24 labels (4 columns × 6 rows), as NativeLMS prints them: each pair is a cell with
// the copy id and, beside it, the vertical label with one layout line per row. Every cell has a
// border to cut along.
public sealed class QuestPdfLabelSheet : ILabelSheet
{
    private const float IdWidth = 15;
    private const float LabelWidth = 25;
    private const float LabelHeight = 40;
    private const float Gap = 4;
    private const int Columns = 4;
    private const int Rows = 6;
    private const float Border = 0.6f;
    private const float Padding = 3;
    private const float FontSize = 14;
    private const float LineHeight = 1.25f;

    static QuestPdfLabelSheet()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        // The bundled Lato is embedded and covers Latin Extended, so labels print the same on any host
        QuestPDF.Settings.UseSystemFonts = false;
        // A character Lato lacks prints blank instead of failing the sheet
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
    }

    public byte[] Render(IReadOnlyList<LabelSheetEntry> entries, string footer)
    {
        return Document.Create(document =>
        {
            foreach (LabelSheetEntry[] page in entries.Chunk(Columns * Rows))
            {
                document.Page(sheet =>
                {
                    sheet.Size(PageSizes.A4);
                    sheet.MarginTop(10, Unit.Millimetre);
                    sheet.MarginBottom(5, Unit.Millimetre);
                    sheet.MarginHorizontal(10, Unit.Millimetre);
                    sheet.Content().Column(rows =>
                    {
                        rows.Spacing(Gap, Unit.Millimetre);
                        foreach (LabelSheetEntry[] row in page.Chunk(Columns))
                        {
                            rows.Item().AlignCenter().Height(LabelHeight, Unit.Millimetre).Row(pairs =>
                            {
                                pairs.Spacing(Gap, Unit.Millimetre);
                                foreach (LabelSheetEntry entry in row)
                                {
                                    pairs.ConstantItem(IdWidth, Unit.Millimetre).Element(Cell).Text($"#{entry.CopyId}").FontSize(9);
                                    pairs.ConstantItem(LabelWidth, Unit.Millimetre).Element(Cell).Column(lines =>
                                    {
                                        foreach (string line in entry.Lines)
                                        {
                                            // One line high, so a line too wide wraps out of it and the whole label shrinks instead
                                            lines.Item().Height(FontSize * LineHeight).AlignCenter().Text(line).Bold().FontSize(FontSize).LineHeight(LineHeight);
                                        }
                                    });
                                }
                            });
                        }
                    });
                    sheet.Footer().Text(text =>
                    {
                        text.DefaultTextStyle(style => style.FontSize(8));
                        text.Span($"{footer}  ·  Página ");
                        text.CurrentPageNumber();
                        text.Span(" de ");
                        text.TotalPages();
                    });
                });
            }
        })
        .WithMetadata(new DocumentMetadata { Title = "Tejuelos" })
        .GeneratePdf();
    }

    // Each label scales down on its own to fit its cell
    private static IContainer Cell(IContainer container)
    {
        return container.Border(Border).Padding(Padding).AlignCenter().AlignMiddle().ScaleToFit();
    }
}
