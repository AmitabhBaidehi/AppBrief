using System.Globalization;
using System.IO;
using AppBrief.Documents.Catalog;
using AppBrief.Documents.Model;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Pdf;

namespace AppBrief.Documents.Writers;

/// <summary>
/// Supported page sizes for PDF export (FR-EXP-04).
/// </summary>
public enum PdfPageSize
{
    A4,
    Letter
}

/// <summary>
/// Writes a <see cref="DocumentModel"/> to a searchable PDF stream using MigraDoc / PDFsharp (FR-EXP-04, FR-EXP-07).
/// </summary>
public static class PdfDocumentWriter
{
    private static readonly Color ForestColor = Color.FromRgb(0x12, 0x37, 0x2A);
    private static readonly Color InkColor = Color.FromRgb(0x1C, 0x2B, 0x24);
    private static readonly Color MutedColor = Color.FromRgb(0x5F, 0x6B, 0x62);
    private static readonly Color SageBandColor = Color.FromRgb(0xE4, 0xED, 0xE0);
    private static readonly Color BorderColor = Color.FromRgb(0xE3, 0xDC, 0xC8);

    public static void Write(DocumentModel model, Stream output, PdfPageSize pageSize = PdfPageSize.A4)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(output);

        var doc = new Document();
        doc.Info.Title = model.Metadata.Title;
        var visibleDocumentId = RecoveryDeliverableMapping.UserVisibleDocumentId(model.Metadata.DocumentId);
        doc.Info.Subject = $"{model.Metadata.ProjectName} - {visibleDocumentId}";
        doc.Info.Author = model.Metadata.ProjectName;

        PdfSharp.Fonts.GlobalFontSettings.FontResolver ??= new BundledFontResolver();

        DefineStyles(doc);
        var temporaryImages = new List<string>();

        // Cover section
        var cover = doc.AddSection();
        ConfigurePageSetup(cover, pageSize);

        var projectPara = cover.AddParagraph(model.Metadata.ProjectName, "CoverProject");
        projectPara.Format.SpaceBefore = Unit.FromCentimeter(4);

        cover.AddParagraph(model.Metadata.Title, "CoverTitle");
        cover.AddParagraph($"Document ID: {visibleDocumentId}  |  Revision: {model.Metadata.Revision}", "CoverMeta");
        cover.AddParagraph($"Generated: {model.Metadata.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture)}", "CoverMeta");

        // Content section
        var body = doc.AddSection();
        ConfigurePageSetup(body, pageSize);
        AddHeaderAndFooter(body, model);

        var tocHeading = body.AddParagraph("Contents", "Heading1");
        tocHeading.Format.OutlineLevel = OutlineLevel.Level1;
        for (var index = 0; index < model.Sections.Count; index++)
        {
            var bookmark = BookmarkFor(index);
            var tocEntry = body.AddParagraph();
            var link = tocEntry.AddHyperlink(bookmark, HyperlinkType.Bookmark);
            link.AddText(model.Sections[index].Title);
            tocEntry.Format.Font.Color = ForestColor;
            tocEntry.Format.SpaceAfter = 3;
        }

        body.AddPageBreak();

        var currentBody = body;
        for (var index = 0; index < model.Sections.Count; index++)
        {
            var section = model.Sections[index];
            var heading = currentBody.AddParagraph(section.Title, "Heading1");
            heading.AddBookmark(BookmarkFor(index));
            heading.Format.OutlineLevel = OutlineLevel.Level1;

            foreach (var element in section.Elements)
            {
                if (element is DiagramImageElement diagram && diagram.Artifact.Width > diagram.Artifact.Height)
                {
                    currentBody = AddContentSection(doc, model, pageSize, Orientation.Landscape);
                    RenderElement(currentBody, element, temporaryImages);
                    currentBody = AddContentSection(doc, model, pageSize, Orientation.Portrait);
                }
                else if (element is TableElement tbl && tbl.Headers.Count > DocumentPageBudgets.MaxMarkdownTableColumns)
                {
                    currentBody = AddContentSection(doc, model, pageSize, Orientation.Landscape);
                    RenderElement(currentBody, element, temporaryImages);
                    currentBody = AddContentSection(doc, model, pageSize, Orientation.Portrait);
                }
                else
                {
                    RenderElement(currentBody, element, temporaryImages);
                }
            }
        }

        var renderer = new PdfDocumentRenderer
        {
            Document = doc
        };
        try
        {
            renderer.RenderDocument();
            renderer.PdfDocument.PageLayout = PdfPageLayout.SinglePage;
            renderer.PdfDocument.Save(output, closeStream: false);
        }
        finally
        {
            foreach (var imagePath in temporaryImages)
            {
                if (File.Exists(imagePath))
                {
                    File.Delete(imagePath);
                }
            }
        }
    }

    private static void ConfigurePageSetup(Section section, PdfPageSize pageSize)
    {
        section.PageSetup.PageFormat = pageSize == PdfPageSize.Letter ? PageFormat.Letter : PageFormat.A4;
        section.PageSetup.TopMargin = Unit.FromCentimeter(2.0);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(2.0);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(2.0);
        section.PageSetup.RightMargin = Unit.FromCentimeter(2.0);
    }

    private static Section AddContentSection(Document document, DocumentModel model, PdfPageSize pageSize, Orientation orientation)
    {
        var section = document.AddSection();
        ConfigurePageSetup(section, pageSize);
        section.PageSetup.Orientation = orientation;
        AddHeaderAndFooter(section, model);
        return section;
    }

    private static void DefineStyles(Document doc)
    {
        var normal = doc.Styles["Normal"]!;
        normal.Font.Name = "Inter";
        normal.Font.Size = 10;
        normal.Font.Color = InkColor;

        var coverProject = doc.Styles.AddStyle("CoverProject", "Normal");
        coverProject.Font.Name = "Source Serif 4";
        coverProject.Font.Size = 13;
        coverProject.Font.Bold = true;
        coverProject.Font.Color = ForestColor;
        coverProject.ParagraphFormat.SpaceAfter = 6;

        var coverTitle = doc.Styles.AddStyle("CoverTitle", "Normal");
        coverTitle.Font.Name = "Source Serif 4";
        coverTitle.Font.Size = 24;
        coverTitle.Font.Bold = true;
        coverTitle.Font.Color = ForestColor;
        coverTitle.ParagraphFormat.SpaceAfter = 12;

        var coverMeta = doc.Styles.AddStyle("CoverMeta", "Normal");
        coverMeta.Font.Size = 10;
        coverMeta.Font.Color = MutedColor;
        coverMeta.ParagraphFormat.SpaceAfter = 4;

        var h1 = doc.Styles.AddStyle("Heading1", "Normal");
        h1.Font.Name = "Source Serif 4";
        h1.Font.Size = 15;
        h1.Font.Bold = true;
        h1.Font.Color = ForestColor;
        h1.ParagraphFormat.SpaceBefore = 14;
        h1.ParagraphFormat.SpaceAfter = 6;
        h1.ParagraphFormat.KeepWithNext = true;

        var h2 = doc.Styles.AddStyle("Heading2", "Normal");
        h2.Font.Name = "Source Serif 4";
        h2.Font.Size = 12;
        h2.Font.Bold = true;
        h2.Font.Color = ForestColor;
        h2.ParagraphFormat.SpaceBefore = 10;
        h2.ParagraphFormat.SpaceAfter = 4;
        h2.ParagraphFormat.KeepWithNext = true;

        var caption = doc.Styles.AddStyle("Caption", "Normal");
        caption.Font.Size = 9;
        caption.Font.Italic = true;
        caption.Font.Color = MutedColor;
        caption.ParagraphFormat.SpaceBefore = 6;
        caption.ParagraphFormat.SpaceAfter = 2;
        caption.ParagraphFormat.KeepWithNext = true;

        var code = doc.Styles.AddStyle("CodeBlock", "Normal");
        code.Font.Name = "Inter";
        code.Font.Size = 8.5;
        code.ParagraphFormat.Shading.Color = SageBandColor;
        code.ParagraphFormat.LeftIndent = 8;
        code.ParagraphFormat.RightIndent = 8;
        code.ParagraphFormat.SpaceBefore = 4;
        code.ParagraphFormat.SpaceAfter = 6;
    }

    private static void AddHeaderAndFooter(Section section, DocumentModel model)
    {
        var header = section.Headers.Primary.AddParagraph($"{model.Metadata.ProjectName} — {model.Metadata.Title}");
        header.Format.Font.Size = 8;
        header.Format.Font.Color = MutedColor;
        header.Format.Alignment = ParagraphAlignment.Right;

        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Font.Size = 8;
        footer.Format.Font.Color = MutedColor;
        footer.Format.Alignment = ParagraphAlignment.Right;
        footer.AddText("Page ");
        footer.AddPageField();
        footer.AddText(" of ");
        footer.AddNumPagesField();
    }

    private static void RenderElement(Section body, DocumentElement element, ICollection<string> temporaryImages)
    {
        switch (element)
        {
            case HeadingElement h:
                var style = h.Level <= 1 ? "Heading1" : "Heading2";
                var hp = body.AddParagraph(h.Text, style);
                hp.Format.OutlineLevel = h.Level <= 1 ? OutlineLevel.Level1 : OutlineLevel.Level2;
                break;

            case ParagraphElement p:
                var para = body.AddParagraph(p.Text);
                para.Format.SpaceAfter = 5;
                break;

            case ClassifiedParagraphElement cp:
                var cpara = body.AddParagraph($"[{cp.Classification}] {cp.Text}");
                cpara.Format.SpaceAfter = 5;
                break;

            case MermaidDiagramElement:
                // Mermaid diagrams are Markdown-native; PDF uses tables or rasterized architecture diagrams.
                break;

            case PageBreakElement:
                body.AddPageBreak();
                break;

            case DiagramImageElement diagram:
                if (!string.IsNullOrWhiteSpace(diagram.Caption))
                {
                    body.AddParagraph(diagram.Caption, "Caption");
                }
                var imagePath = Path.Combine(Path.GetTempPath(), "appbrief-diagram-" + Guid.NewGuid().ToString("N") + ".png");
                File.WriteAllBytes(imagePath, diagram.Artifact.Png.ToArray());
                temporaryImages.Add(imagePath);
                var imageParagraph = body.AddParagraph();
                var image = imageParagraph.AddImage(imagePath);
                image.LockAspectRatio = true;
                var (fitWIn, fitHIn) = DocxDocumentWriter.ComputeFittedSizeInches(diagram.Artifact.Width, diagram.Artifact.Height);
                var maxPdfWIn = body.PageSetup.Orientation == Orientation.Landscape ? 9.4 : 6.45;
                var pdfScale = Math.Min(1.0, maxPdfWIn / Math.Max(0.01, fitWIn));
                image.Width = Unit.FromInch(fitWIn * pdfScale);
                image.Height = Unit.FromInch(fitHIn * pdfScale);
                imageParagraph.Format.KeepTogether = true;
                body.AddParagraph($"Diagram description: {diagram.Artifact.AltText}", "Caption");
                break;

            case TableElement table:
                RenderTable(body, table);
                break;
        }
    }

    private static void RenderTable(Section body, TableElement tableModel)
    {
        if (!string.IsNullOrWhiteSpace(tableModel.Caption))
        {
            body.AddParagraph(tableModel.Caption, "Caption");
        }

        if (tableModel.Headers.Count == 0)
        {
            return;
        }

        var table = body.AddTable();
        table.Borders.Color = BorderColor;
        table.Borders.Width = 0.5;
        table.Format.SpaceAfter = 8;

        var isLandscape = body.PageSetup.Orientation == Orientation.Landscape;
        var usableWidthInches = isLandscape
            ? DocumentPageBudgets.LandscapeContentWidthInches
            : DocumentPageBudgets.PortraitContentWidthInches;
        var totalPoints = (int)Math.Round(usableWidthInches * 72.0);
        var colWidthsPts = DocumentPageBudgets.ComputeColumnWidths(
            tableModel.Headers,
            tableModel.Rows.Select(r => r.Cells.Select(c => DocumentPageBudgets.TruncateCell(c.Text)).ToArray()),
            totalPoints);

        for (var i = 0; i < tableModel.Headers.Count; i++)
        {
            var col = table.AddColumn(Unit.FromPoint(colWidthsPts[i]));
            col.Format.Alignment = ParagraphAlignment.Left;
        }

        var headerRow = table.AddRow();
        headerRow.HeadingFormat = true;
        headerRow.Shading.Color = ForestColor;
        headerRow.Format.Font.Color = Colors.White;
        headerRow.Format.Font.Bold = true;
        headerRow.Format.Font.Size = 8.5;

        for (var i = 0; i < tableModel.Headers.Count; i++)
        {
            headerRow.Cells[i].AddParagraph(DocumentPageBudgets.TruncateCell(tableModel.Headers[i]));
        }

        for (var r = 0; r < tableModel.Rows.Count; r++)
        {
            var row = table.AddRow();
            row.Format.Font.Size = 8.5;
            if (r % 2 == 1)
            {
                row.Shading.Color = SageBandColor;
            }

            var cells = tableModel.Rows[r].Cells;
            for (var c = 0; c < tableModel.Headers.Count; c++)
            {
                var rawText = c < cells.Count ? cells[c].Text : string.Empty;
                var truncated = DocumentPageBudgets.TruncateCell(rawText);
                row.Cells[c].AddParagraph(DocumentPageBudgets.InsertSoftWrapOpportunities(truncated));
            }
        }
    }

    private static string BookmarkFor(int index) => $"section-{index + 1}";

    private sealed class BundledFontResolver : PdfSharp.Fonts.IFontResolver
    {
        private const string ResourcePrefix = "AppBrief.Documents.Assets.Fonts.";

        public PdfSharp.Fonts.FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            var isSerif = familyName.Equals("Source Serif 4", StringComparison.OrdinalIgnoreCase);
            var face = (isSerif ? "SourceSerif4" : "Inter") + (isBold ? "-Bold" : "-Regular") + ".ttf";
            return new PdfSharp.Fonts.FontResolverInfo(face, false, isItalic);
        }

        public byte[]? GetFont(string faceName)
        {
            using var stream = typeof(PdfDocumentWriter).Assembly.GetManifestResourceStream(ResourcePrefix + faceName);
            if (stream is null)
            {
                return null;
            }

            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
    }
}
