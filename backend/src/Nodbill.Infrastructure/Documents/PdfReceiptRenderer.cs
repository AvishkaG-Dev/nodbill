using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using Nodbill.Application.Abstractions.Documents;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;
using PdfSharp.Fonts;

namespace Nodbill.Infrastructure.Documents;

/// <summary>Always light, one column, and made to be printed.</summary>
internal sealed class PdfReceiptRenderer : IReceiptRenderer
{
    private static readonly Color Ink = new(0x1c, 0x2b, 0x2a), Muted = new(0x55, 0x64, 0x5f), Line = new(0xd5, 0xdd, 0xdb), Green = new(0x0f, 0x76, 0x6e);

    static PdfReceiptRenderer() => GlobalFontSettings.FontResolver ??= new NotoSans();

    public byte[] Render(Receipt receipt)
    {
        var (quote, decision) = (receipt.Quote, receipt.Decision);
        var document = new Document { Info = { Title = $"{QuoteDecision.NumberText(decision.Number!.Value)} approval receipt", Author = receipt.OrganizationName } };
        var normal = document.Styles[StyleNames.Normal]!;
        (normal.Font.Name, normal.Font.Size, normal.Font.Color) = (NotoSans.Name, 10.5, Ink);
        normal.ParagraphFormat.SpaceAfter = "1mm";

        var page = document.AddSection();
        page.PageSetup.PageFormat = PageFormat.A4;
        page.PageSetup.LeftMargin = page.PageSetup.RightMargin = "25mm";
        page.PageSetup.TopMargin = page.PageSetup.BottomMargin = "22mm";

        Text(page, receipt.OrganizationName, 12, bold: true);
        Text(page, "Approval receipt", 10.5, color: Muted, after: "8mm");
        Text(page, $"Approved, {QuoteDecision.NumberText(decision.Number.Value)}", 11, bold: true, color: Green);
        Text(page, quote.Title, 20, bold: true);
        Text(page, $"{receipt.ProjectName}, for {receipt.CustomerName}", 10.5, color: Muted, after: "8mm");
        Text(page, "What is included", 10.5, bold: true);
        Text(page, quote.Included, 10.5, after: "5mm");
        if (quote.NotIncluded != "")
        {
            Text(page, "What is not included", 10.5, bold: true);
            Text(page, quote.NotIncluded, 10.5, after: "5mm");
        }

        var table = page.AddTable();
        table.AddColumn("55mm");
        table.AddColumn("105mm");
        Row(table, "Approved by", receipt.DecidedBy);
        Row(table, "Date and time", decision.DecidedAt.UtcDateTime.ToString("d MMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture));
        Row(table, "Quote version", quote.Version.ToString(CultureInfo.InvariantCulture));
        Row(table, "Work", string.Create(CultureInfo.InvariantCulture, $"{quote.Hours:0.##} {(quote.Hours == 1 ? "hour" : "hours")} at {Money.Text(quote.HourlyRate, quote.Currency)}"));
        Row(table, "Added time", quote.AddedWorkingDays switch { 0 => "None", 1 => "1 working day", var days => string.Create(CultureInfo.InvariantCulture, $"{days} working days") });
        Row(table, "New due date", decision.DueDateAfter?.ToString("d MMM yyyy", CultureInfo.InvariantCulture) ?? "Not set yet");
        if (decision.Comment != "") Row(table, "Comment", decision.Comment);
        Row(table, "Approved price", Money.Text(quote.Total, quote.Currency), size: 16);
        Text(page, "This is a record of the decision made in Nodbill. It is not an invoice.", 9, color: Muted, before: "8mm");

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        using var file = new MemoryStream();
        renderer.PdfDocument.Save(file, closeStream: false);
        return file.ToArray();
    }

    private static void Text(Section page, string text, double size, bool bold = false, Color? color = null, string after = "1mm", string before = "0mm")
    {
        var paragraph = page.AddParagraph();
        Lines(paragraph, text);
        (paragraph.Format.Font.Size, paragraph.Format.Font.Bold, paragraph.Format.Font.Color) = (size, bold, color ?? Ink);
        (paragraph.Format.SpaceAfter, paragraph.Format.SpaceBefore) = (after, before);
    }

    private static void Row(Table table, string name, string value, double size = 10.5)
    {
        var row = table.AddRow();
        (row.TopPadding, row.BottomPadding) = ("1.8mm", "1.2mm");
        (row.Borders.Top.Width, row.Borders.Top.Color) = (0.5, Line);
        row.Cells[0].AddParagraph(name).Format.Font.Color = Muted;
        var text = row.Cells[1].AddParagraph();
        Lines(text, value);
        (text.Format.Alignment, text.Format.Font.Size, text.Format.Font.Bold) = (ParagraphAlignment.Right, size, true);
    }

    // AddText treats a line break as a space.
    private static void Lines(Paragraph paragraph, string text)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) paragraph.AddLineBreak();
            paragraph.AddText(lines[i]);
        }
    }

    /// <summary>A font inside the program, so the receipt looks the same on every server.</summary>
    private sealed class NotoSans : IFontResolver
    {
        public const string Name = "Noto Sans";
        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) => new(isBold ? "Bold" : "Regular");

        public byte[] GetFont(string faceName)
        {
            using var font = typeof(NotoSans).Assembly.GetManifestResourceStream($"Nodbill.Infrastructure.Documents.Fonts.NotoSans-{faceName}.ttf")!;
            using var copy = new MemoryStream();
            font.CopyTo(copy);
            return copy.ToArray();
        }
    }
}
