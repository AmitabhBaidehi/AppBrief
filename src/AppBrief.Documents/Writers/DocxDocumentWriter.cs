using System.Globalization;
using System.IO;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using AppBrief.Documents.Catalog;
using AppBrief.Documents.Model;
using W = DocumentFormat.OpenXml.Wordprocessing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace AppBrief.Documents.Writers;

/// <summary>
/// Streamlined OpenXml DOCX generator meeting FR-EXP-01, FR-EXP-03, FR-EXP-07, FR-EXP-08.
/// Produces cover page, document control table, TOC, headers/footers with page numbers, banded tables, and captions.
/// Conforms to ECMA-376 strict element sequencing for zero OpenXmlValidator schema errors.
/// </summary>
public static class DocxDocumentWriter
{
    private const string FontFamily = "Calibri";
    private const string PrimaryColorHex = "003366"; // Deep navy
    private const string SecondaryColorHex = "5B9BD5"; // Soft blue
    private const string ZebraLightHex = "F2F4F7"; // Banded row light gray
    private const string BorderColorHex = "D3D3D3";

    public static void Write(DocumentModel document, Stream outputStream)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(outputStream);

        using var wordDoc = WordprocessingDocument.Create(outputStream, WordprocessingDocumentType.Document, autoSave: true);
        var mainPart = wordDoc.AddMainDocumentPart();
        mainPart.Document = new Document();
        var body = mainPart.Document.AppendChild(new Body());

        // Document language & core styles
        AddStylesPart(mainPart);
        AddDocumentSettingsPart(mainPart);

        // Header and Footer parts
        var visibleDocumentId = RecoveryDeliverableMapping.UserVisibleDocumentId(document.Metadata.DocumentId);
        var (headerPartId, footerPartId) = AddHeaderFooterParts(mainPart, document.Metadata.ProjectName, visibleDocumentId);
        uint drawingId = 1;

        // 1. Cover Page
        BuildCoverPage(body, document.Metadata);

        // 2. Document Control Table
        BuildDocumentControlTable(body, document.Metadata);

        // Page break after front matter
        body.AppendChild(new Paragraph(new Run(new Break { Type = BreakValues.Page })));

        // 3. Table of Contents
        BuildTableOfContents(body);

        // Page break after TOC
        body.AppendChild(new Paragraph(new Run(new Break { Type = BreakValues.Page })));

        // 4. Sections & Content
        foreach (var section in document.Sections)
        {
            // Section Title (Heading 1)
            body.AppendChild(CreateHeading(section.Title, 1));

            foreach (var element in section.Elements)
            {
                switch (element)
                {
                    case HeadingElement h:
                        body.AppendChild(CreateHeading(h.Text, h.Level));
                        break;

                    case ParagraphElement p:
                        body.AppendChild(CreateParagraph(p.Text, p.Confidence));
                        break;

                    case ClassifiedParagraphElement p:
                        body.AppendChild(CreateParagraph($"[{p.Classification}] {p.Text}", DocumentElementConfidence.None));
                        break;

                    case TableElement tbl:
                        var useLandscape = tbl.Headers.Count > DocumentPageBudgets.MaxMarkdownTableColumns;
                        if (useLandscape)
                        {
                            body.AppendChild(new Paragraph(new ParagraphProperties(CreateSectionProperties(headerPartId, footerPartId, isLandscape: false))));
                        }
                        if (!string.IsNullOrWhiteSpace(tbl.Caption))
                        {
                            body.AppendChild(CreateCaption(tbl.Caption, tbl.Confidence));
                        }
                        if (tbl.Headers.Count > 0)
                        {
                            body.AppendChild(CreateTable(tbl, useLandscape));
                        }
                        // Add spacing after table
                        body.AppendChild(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { After = "120" })));
                        if (useLandscape)
                        {
                            body.AppendChild(new Paragraph(new ParagraphProperties(CreateSectionProperties(headerPartId, footerPartId, isLandscape: true))));
                        }
                        break;

                    case PageBreakElement:
                        body.AppendChild(new Paragraph(new Run(new Break { Type = BreakValues.Page })));
                        break;

                    case DiagramImageElement image:
                        if (!string.IsNullOrWhiteSpace(image.Caption))
                        {
                            body.AppendChild(CreateCaption(image.Caption, DocumentElementConfidence.Confirmed));
                        }
                        body.AppendChild(CreateImageParagraph(mainPart, image, drawingId++));
                        break;

                    case MermaidDiagramElement:
                        // Mermaid diagrams are Markdown-native; DOCX uses tables or rasterized architecture diagrams.
                        break;
                }
            }
        }

        // Section Properties (Links Header & Footer, Page Setup, Margin)
        body.AppendChild(CreateSectionProperties(headerPartId, footerPartId, isLandscape: false));

        mainPart.Document.Save();
    }

    private static SectionProperties CreateSectionProperties(string headerPartId, string footerPartId, bool isLandscape)
    {
        var sectPr = new SectionProperties();
        sectPr.AppendChild(new HeaderReference { Type = HeaderFooterValues.Default, Id = headerPartId });
        sectPr.AppendChild(new FooterReference { Type = HeaderFooterValues.Default, Id = footerPartId });
        if (isLandscape)
        {
            sectPr.AppendChild(new PageSize
            {
                Width = 15840,
                Height = 12240,
                Orient = PageOrientationValues.Landscape
            });
        }
        else
        {
            sectPr.AppendChild(new PageSize
            {
                Width = 12240,
                Height = 15840,
                Orient = PageOrientationValues.Portrait
            });
        }
        sectPr.AppendChild(new PageMargin
        {
            Top = 1440,
            Bottom = 1440,
            Left = 1440,
            Right = 1440,
            Header = 720,
            Footer = 720
        });
        return sectPr;
    }

    private static void BuildCoverPage(Body body, DocumentMetadata meta)
    {
        // Spacing before title
        body.AppendChild(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { Before = "2400" })));

        // Document Title: strictly fonts -> b -> color -> sz
        var titleRunPr = new RunProperties();
        titleRunPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        titleRunPr.AppendChild(new Bold());
        titleRunPr.AppendChild(new Color { Val = PrimaryColorHex });
        titleRunPr.AppendChild(new FontSize { Val = "64" }); // 32pt

        var titlePara = new Paragraph(
            new ParagraphProperties(
                new SpacingBetweenLines { After = "240" },
                new Justification { Val = JustificationValues.Left }),
            new Run(titleRunPr, new Text(meta.Title)));
        body.AppendChild(titlePara);

        // Project Subtitle
        var projRunPr = new RunProperties();
        projRunPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        projRunPr.AppendChild(new Color { Val = SecondaryColorHex });
        projRunPr.AppendChild(new FontSize { Val = "32" }); // 16pt

        var projectLine = meta.ProjectName.StartsWith("Project:", StringComparison.OrdinalIgnoreCase)
            ? meta.ProjectName
            : $"Project: {meta.ProjectName}";
        var projPara = new Paragraph(
            new ParagraphProperties(
                new SpacingBetweenLines { After = "480" },
                new Justification { Val = JustificationValues.Left }),
            new Run(projRunPr, new Text(projectLine)));
        body.AppendChild(projPara);

        // Spacing before metadata
        body.AppendChild(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { Before = "1800" })));

        var detailsRunPr = new RunProperties();
        detailsRunPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        detailsRunPr.AppendChild(new Color { Val = "666666" });
        detailsRunPr.AppendChild(new FontSize { Val = "22" });

        var detailsPara = new Paragraph(
            new ParagraphProperties(
                new SpacingBetweenLines { Line = "360", LineRule = LineSpacingRuleValues.Auto },
                new Justification { Val = JustificationValues.Left }),
            new Run(
                detailsRunPr,
                new Text($"Deliverable ID: {RecoveryDeliverableMapping.UserVisibleDocumentId(meta.DocumentId)}"),
                new Break(),
                new Text($"Revision: {meta.Revision}"),
                new Break(),
                new Text($"Generated: {meta.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC"),
                new Break(),
                new Text($"Author: {meta.Author}"),
                new Break(),
                new Text($"Status: {meta.Status}")));
        body.AppendChild(detailsPara);
    }

    private static void BuildDocumentControlTable(Body body, DocumentMetadata meta)
    {
        body.AppendChild(CreateHeading("Document Control", 2));

        var table = new Table();
        table.AppendChild(CreateTableProperties());

        var grid = new TableGrid();
        grid.AppendChild(new GridColumn { Width = "3000" });
        grid.AppendChild(new GridColumn { Width = "6000" });
        table.AppendChild(grid);

        table.AppendChild(CreateControlRow("Property", "Specification / Value", isHeader: true));
        table.AppendChild(CreateControlRow("Document Title", meta.Title));
        table.AppendChild(CreateControlRow("Project Name", meta.ProjectName));
            table.AppendChild(CreateControlRow("Document Identifier", RecoveryDeliverableMapping.UserVisibleDocumentId(meta.DocumentId)));
        table.AppendChild(CreateControlRow("Revision", meta.Revision));
        table.AppendChild(CreateControlRow("Publication Date", meta.CreatedAtUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        table.AppendChild(CreateControlRow("Prepared By", meta.Author));
        table.AppendChild(CreateControlRow("Reviewer", "To be filled"));
        table.AppendChild(CreateControlRow("Approver", "To be filled"));
        table.AppendChild(CreateControlRow("Classification", "To be filled"));
        table.AppendChild(CreateControlRow("Distribution", "To be filled"));
        table.AppendChild(CreateControlRow("Lifecycle Status", meta.Status));

        body.AppendChild(table);
        body.AppendChild(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { After = "240" })));

        body.AppendChild(CreateHeading("Revision History", 2));
        body.AppendChild(CreateTable(new TableElement(
            RevisionHistoryHeaders,
            new[]
            {
                new Model.TableRow(new[]
                {
                    new Model.TableCell(meta.Revision),
                    new Model.TableCell(meta.CreatedAtUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                    new Model.TableCell(meta.Author),
                    new Model.TableCell("To be filled")
                })
            })));
        body.AppendChild(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { After = "240" })));

        body.AppendChild(CreateHeading("Confidence & Provenance Legend", 2));
        body.AppendChild(CreateTable(new TableElement(
            LegendHeaders,
            new[]
            {
                new Model.TableRow(new[] { new Model.TableCell("CONFIRMED"), new Model.TableCell("Directly extracted from analysed source code, configuration, or database schema with deterministic provenance.") }),
                new Model.TableRow(new[] { new Model.TableCell("EvidenceBased"), new Model.TableCell("Synthesized from cited Fact Store evidence and verified against the section's evidence bundle.") }),
                new Model.TableRow(new[] { new Model.TableCell("Unknown"), new Model.TableCell("Evidence is missing, incomplete, or could not be verified against the cited bundle; requires human confirmation.") }),
                new Model.TableRow(new[] { new Model.TableCell("INFERRED"), new Model.TableCell("Deterministically inferred from observed patterns or heuristics with source file:line evidence; requires verification.") })
            })));
        body.AppendChild(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { After = "240" })));
    }

    private static readonly string[] RevisionHistoryHeaders = ["Revision", "Date", "Author", "Description"];
    private static readonly string[] LegendHeaders = ["Tag", "Meaning"];

    private static void AddDocumentSettingsPart(MainDocumentPart mainPart)
    {
        var settingsPart = mainPart.AddNewPart<DocumentSettingsPart>();
        settingsPart.Settings = new Settings(new UpdateFieldsOnOpen { Val = true });
        settingsPart.Settings.Save();
    }

    private static W.TableRow CreateControlRow(string key, string val, bool isHeader = false)
    {
        var row = new W.TableRow(new TableRowProperties(new CantSplit()));

        var rPrKey = new RunProperties();
        rPrKey.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        rPrKey.AppendChild(new Bold());
        rPrKey.AppendChild(new Color { Val = isHeader ? "FFFFFF" : "333333" });
        rPrKey.AppendChild(new FontSize { Val = "20" });

        var c1 = new W.TableCell(
            new TableCellProperties(
                new TableCellWidth { Type = TableWidthUnitValues.Dxa, Width = "3000" },
                new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = isHeader ? PrimaryColorHex : "FAFAFA" }),
            new Paragraph(
                new ParagraphProperties(new SpacingBetweenLines { Before = "60", After = "60" }),
                new Run(rPrKey, new Text(key))));

        var rPrVal = new RunProperties();
        rPrVal.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        if (isHeader) rPrVal.AppendChild(new Bold());
        rPrVal.AppendChild(new Color { Val = isHeader ? "FFFFFF" : "333333" });
        rPrVal.AppendChild(new FontSize { Val = "20" });

        var c2 = new W.TableCell(
            new TableCellProperties(
                new TableCellWidth { Type = TableWidthUnitValues.Dxa, Width = "6000" },
                new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = isHeader ? PrimaryColorHex : "FFFFFF" }),
            new Paragraph(
                new ParagraphProperties(new SpacingBetweenLines { Before = "60", After = "60" }),
                new Run(rPrVal, new Text(val))));

        row.AppendChild(c1);
        row.AppendChild(c2);
        return row;
    }

    private static void BuildTableOfContents(Body body)
    {
        body.AppendChild(CreateHeading("Table of Contents", 1));

        var tocRunPr = new RunProperties();
        tocRunPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        tocRunPr.AppendChild(new Italic());
        tocRunPr.AppendChild(new Color { Val = "777777" });

        var p = new Paragraph(
            new ParagraphProperties(new SpacingBetweenLines { After = "120" }),
            new Run(new FieldChar { FieldCharType = FieldCharValues.Begin }),
            new Run(new FieldCode { Space = SpaceProcessingModeValues.Preserve, Text = " TOC \\o \"1-3\" \\h \\z \\u " }),
            new Run(new FieldChar { FieldCharType = FieldCharValues.Separate }),
            new Run(tocRunPr, new Text("(Table of contents automatically populated upon document open)")),
            new Run(new FieldChar { FieldCharType = FieldCharValues.End }));

        body.AppendChild(p);
    }

    private static Paragraph CreateHeading(string text, int level)
    {
        var fontSize = level switch
        {
            1 => "36", // 18pt
            2 => "28", // 14pt
            3 => "24", // 12pt
            _ => "22"
        };

        var color = level == 1 ? PrimaryColorHex : "2E4053";
        var beforeSpacing = level == 1 ? "360" : "240";

        var rPr = new RunProperties();
        rPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        rPr.AppendChild(new Bold());
        rPr.AppendChild(new Color { Val = color });
        rPr.AppendChild(new FontSize { Val = fontSize });

        var pPr = new ParagraphProperties();
        pPr.AppendChild(new ParagraphStyleId { Val = $"Heading{level}" });
        pPr.AppendChild(new KeepNext());
        pPr.AppendChild(new SpacingBetweenLines { Before = beforeSpacing, After = "120" });

        return new Paragraph(pPr, new Run(rPr, new Text(text)));
    }

    private static Paragraph CreateParagraph(string text, DocumentElementConfidence conf)
    {
        var p = new Paragraph(
            new ParagraphProperties(
                new SpacingBetweenLines { Before = "60", After = "100", Line = "276", LineRule = LineSpacingRuleValues.Auto }));

        if (conf != DocumentElementConfidence.None)
        {
            var badgeText = conf.ToString().ToUpperInvariant();
            var badgeColor = conf switch
            {
                DocumentElementConfidence.Confirmed => "0E6655", // Forest teal
                DocumentElementConfidence.Inferred => "B7950B", // Amber
                DocumentElementConfidence.Skipped => "884EA0", // Purple
                _ => "555555"
            };

            var badgeRunPr = new RunProperties();
            badgeRunPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
            badgeRunPr.AppendChild(new Bold());
            badgeRunPr.AppendChild(new Color { Val = badgeColor });
            badgeRunPr.AppendChild(new FontSize { Val = "18" });

            p.AppendChild(new Run(badgeRunPr, new Text($"[{badgeText}] ")));
        }

        var textRunPr = new RunProperties();
        textRunPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        textRunPr.AppendChild(new Color { Val = "222222" });
        textRunPr.AppendChild(new FontSize { Val = "21" });

        p.AppendChild(new Run(textRunPr, new Text(text) { Space = SpaceProcessingModeValues.Preserve }));

        return p;
    }

    private static Paragraph CreateCaption(string text, DocumentElementConfidence conf)
    {
        var captionText = conf != DocumentElementConfidence.None
            ? $"[{conf.ToString().ToUpperInvariant()}] {text}"
            : text;

        var rPr = new RunProperties();
        rPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        rPr.AppendChild(new Bold());
        rPr.AppendChild(new Italic());
        rPr.AppendChild(new Color { Val = "444444" });
        rPr.AppendChild(new FontSize { Val = "19" });

        var pPr = new ParagraphProperties();
        pPr.AppendChild(new KeepNext());
        pPr.AppendChild(new SpacingBetweenLines { Before = "120", After = "60" });

        return new Paragraph(pPr, new Run(rPr, new Text($"Table: {captionText}")));
    }

    private static Paragraph CreateImageParagraph(MainDocumentPart mainPart, DiagramImageElement image, uint drawingId)
    {
        var artifact = image.Artifact;
        if (artifact.Png.Length == 0 || artifact.Width <= 0 || artifact.Height <= 0)
        {
            throw new InvalidDataException("The diagram image has no usable PNG data or dimensions.");
        }

        var imagePart = mainPart.AddImagePart(ImagePartType.Png);
        using (var stream = new MemoryStream(artifact.Png.ToArray(), writable: false))
        {
            imagePart.FeedData(stream);
        }

        var relationshipId = mainPart.GetIdOfPart(imagePart);
        var (widthIn, heightIn) = ComputeFittedSizeInches(artifact.Width, artifact.Height);
        const long emusPerInch = 914_400;
        var widthEmu = (long)Math.Round(widthIn * emusPerInch);
        var heightEmu = (long)Math.Round(heightIn * emusPerInch);
        var drawing = new Drawing(
            new DW.Inline(
                new DW.Extent { Cx = widthEmu, Cy = heightEmu },
                new DW.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
                new DW.DocProperties { Id = drawingId, Name = $"Diagram {drawingId}", Description = artifact.AltText },
                new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
                new A.Graphic(
                    new A.GraphicData(
                        new PIC.Picture(
                            new PIC.NonVisualPictureProperties(
                                new PIC.NonVisualDrawingProperties { Id = drawingId, Name = $"Diagram {drawingId}.png", Description = artifact.AltText },
                                new PIC.NonVisualPictureDrawingProperties()),
                            new PIC.BlipFill(
                                new A.Blip { Embed = relationshipId },
                                new A.Stretch(new A.FillRectangle())),
                            new PIC.ShapeProperties(
                                new A.Transform2D(
                                    new A.Offset { X = 0L, Y = 0L },
                                    new A.Extents { Cx = widthEmu, Cy = heightEmu }),
                                new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })))
                    { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" })));

        return new Paragraph(new Run(drawing));
    }

    /// <summary>Fits diagram pixel dimensions (at 96 DPI) inside the 6.45in x 8.5in printable page box.</summary>
    public static (double WidthInches, double HeightInches) ComputeFittedSizeInches(double widthPx, double heightPx)
    {
        const double maxWidthInches = 6.45;
        const double maxHeightInches = 8.5;
        if (widthPx <= 0 || heightPx <= 0)
        {
            return (maxWidthInches, maxHeightInches);
        }

        var naturalWidthIn = widthPx / 96.0;
        var naturalHeightIn = heightPx / 96.0;
        var scale = Math.Min(1.0, Math.Min(maxWidthInches / naturalWidthIn, maxHeightInches / naturalHeightIn));
        return (naturalWidthIn * scale, naturalHeightIn * scale);
    }

    private static Table CreateTable(TableElement tbl, bool isLandscape = false)
    {
        var totalWidthDxa = (int)Math.Round(
            (isLandscape ? DocumentPageBudgets.LandscapeContentWidthInches : DocumentPageBudgets.PortraitContentWidthInches)
            * DocumentPageBudgets.DxaPerInch);
        var colWidths = DocumentPageBudgets.ComputeColumnWidths(
            tbl.Headers,
            tbl.Rows.Select(r => r.Cells.Select(c => DocumentPageBudgets.TruncateCell(c.Text)).ToArray()),
            totalWidthDxa);

        var table = new Table();
        table.AppendChild(CreateTableProperties(totalWidthDxa));

        var grid = new TableGrid();
        for (int i = 0; i < tbl.Headers.Count; i++)
        {
            grid.AppendChild(new GridColumn { Width = colWidths[i].ToString(CultureInfo.InvariantCulture) });
        }
        table.AppendChild(grid);

        // Header row
        var headerRow = new W.TableRow(new TableRowProperties(new TableHeader(), new CantSplit()));
        for (int i = 0; i < tbl.Headers.Count; i++)
        {
            var headerRunPr = new RunProperties();
            headerRunPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
            headerRunPr.AppendChild(new Bold());
            headerRunPr.AppendChild(new Color { Val = "FFFFFF" });
            headerRunPr.AppendChild(new FontSize { Val = "19" });

            var cell = new W.TableCell(
                new TableCellProperties(
                    new TableCellWidth { Type = TableWidthUnitValues.Dxa, Width = colWidths[i].ToString(CultureInfo.InvariantCulture) },
                    new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = PrimaryColorHex }),
                new Paragraph(
                    new ParagraphProperties(new SpacingBetweenLines { Before = "60", After = "60" }),
                    new Run(headerRunPr, new Text(DocumentPageBudgets.TruncateCell(tbl.Headers[i])))));
            headerRow.AppendChild(cell);
        }
        table.AppendChild(headerRow);

        // Data rows (banded)
        for (int r = 0; r < tbl.Rows.Count; r++)
        {
            var rowData = tbl.Rows[r];
            var isZebra = (r % 2) == 1;
            var fill = isZebra ? ZebraLightHex : "FFFFFF";

            var row = new W.TableRow(new TableRowProperties(new CantSplit()));
            for (int c = 0; c < tbl.Headers.Count; c++)
            {
                var rawVal = c < rowData.Cells.Count ? rowData.Cells[c].Text : string.Empty;
                var val = DocumentPageBudgets.TruncateCell(rawVal);

                var cellRunPr = new RunProperties();
                cellRunPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
                cellRunPr.AppendChild(new Color { Val = "222222" });
                cellRunPr.AppendChild(new FontSize { Val = "18" });

                var cell = new W.TableCell(
                    new TableCellProperties(
                        new TableCellWidth { Type = TableWidthUnitValues.Dxa, Width = colWidths[c].ToString(CultureInfo.InvariantCulture) },
                        new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = fill }),
                    new Paragraph(
                        new ParagraphProperties(new SpacingBetweenLines { Before = "40", After = "40" }),
                        new Run(cellRunPr, new Text(val) { Space = SpaceProcessingModeValues.Preserve })));
                row.AppendChild(cell);
            }
            table.AppendChild(row);
        }

        return table;
    }

    private static TableProperties CreateTableProperties(int totalWidthDxa = 9288)
    {
        return new TableProperties(
            new TableWidth { Type = TableWidthUnitValues.Dxa, Width = totalWidthDxa.ToString(CultureInfo.InvariantCulture) },
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4, Color = BorderColorHex },
                new LeftBorder { Val = BorderValues.None },
                new BottomBorder { Val = BorderValues.Single, Size = 4, Color = BorderColorHex },
                new RightBorder { Val = BorderValues.None },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 2, Color = BorderColorHex },
                new InsideVerticalBorder { Val = BorderValues.None }),
            new TableLayout { Type = TableLayoutValues.Fixed },
            new TableCellMarginDefault(
                new TopMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                new LeftMargin { Width = "120", Type = TableWidthUnitValues.Dxa },
                new BottomMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                new RightMargin { Width = "120", Type = TableWidthUnitValues.Dxa }),
            new TableLook { Val = "04A0" });
    }

    private static (string HeaderPartId, string FooterPartId) AddHeaderFooterParts(MainDocumentPart mainPart, string projectName, string docId)
    {
        var headerPart = mainPart.AddNewPart<HeaderPart>();
        var headerRunPr = new RunProperties();
        headerRunPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        headerRunPr.AppendChild(new Italic());
        headerRunPr.AppendChild(new Color { Val = "777777" });
        headerRunPr.AppendChild(new FontSize { Val = "16" });

        var headerPara = new Paragraph(
            new ParagraphProperties(
                new ParagraphBorders(new BottomBorder { Val = BorderValues.Single, Size = 4, Color = SecondaryColorHex }),
                new SpacingBetweenLines { After = "120" }),
            new Run(headerRunPr, new Text($"AppBrief Automated Deliverable | {projectName} | {docId}")));
        headerPart.Header = new Header(headerPara);
        headerPart.Header.Save();

        var footerPart = mainPart.AddNewPart<FooterPart>();

        Func<RunProperties> makeFooterRunPr = () =>
        {
            var rp = new RunProperties();
            rp.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
            rp.AppendChild(new Color { Val = "777777" });
            rp.AppendChild(new FontSize { Val = "16" });
            return rp;
        };

        var pageSimpleField = new SimpleField { Instruction = "PAGE" };
        pageSimpleField.AppendChild(new Run(makeFooterRunPr(), new Text("1")));

        var numPagesSimpleField = new SimpleField { Instruction = "NUMPAGES" };
        numPagesSimpleField.AppendChild(new Run(makeFooterRunPr(), new Text("1")));

        var footerPara = new Paragraph(
            new ParagraphProperties(
                new ParagraphBorders(new TopBorder { Val = BorderValues.Single, Size = 4, Color = BorderColorHex }),
                new SpacingBetweenLines { Before = "120" },
                new Justification { Val = JustificationValues.Right }),
            new Run(makeFooterRunPr(), new Text("Page ")),
            pageSimpleField,
            new Run(makeFooterRunPr(), new Text(" of ")),
            numPagesSimpleField);

        footerPart.Footer = new Footer(footerPara);
        footerPart.Footer.Save();

        return (mainPart.GetIdOfPart(headerPart), mainPart.GetIdOfPart(footerPart));
    }

    private static void AddStylesPart(MainDocumentPart mainPart)
    {
        var stylesPart = mainPart.AddNewPart<StyleDefinitionsPart>();
        var styles = new Styles();

        var normalRunPr = new StyleRunProperties();
        normalRunPr.AppendChild(new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily });
        normalRunPr.AppendChild(new FontSize { Val = "21" });
        normalRunPr.AppendChild(new Languages { Val = "en-US" });

        var normalStyle = new Style
        {
            Type = StyleValues.Paragraph,
            StyleId = "Normal",
            Default = true,
            StyleName = new StyleName { Val = "Normal" },
            StyleRunProperties = normalRunPr
        };
        styles.AppendChild(normalStyle);

        for (int i = 1; i <= 3; i++)
        {
            var hStyle = new Style
            {
                Type = StyleValues.Paragraph,
                StyleId = $"Heading{i}",
                StyleName = new StyleName { Val = $"heading {i}" },
                BasedOn = new BasedOn { Val = "Normal" },
                NextParagraphStyle = new NextParagraphStyle { Val = "Normal" },
                UIPriority = new UIPriority { Val = 9 },
                PrimaryStyle = new PrimaryStyle()
            };
            styles.AppendChild(hStyle);
        }

        stylesPart.Styles = styles;
        styles.Save();
    }
}
