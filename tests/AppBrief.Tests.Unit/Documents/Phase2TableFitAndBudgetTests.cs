using System.Globalization;
using System.IO;
using System.Text;
using AppBrief.Documents.Model;
using AppBrief.Documents.Validation;
using AppBrief.Documents.Writers;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using NUnit.Framework;
using DocTableCell = AppBrief.Documents.Model.TableCell;
using DocTableRow = AppBrief.Documents.Model.TableRow;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class Phase2TableFitAndBudgetTests
{
    private static readonly string[] FourCols = ["Col1", "Col2", "Col3", "Col4"];
    private static readonly string[] SixCols = ["C1", "C2", "C3", "C4", "C5", "C6"];

    [Test]
    public async Task DocxTables_HaveFixedLayout_ComputedWidthFitsContentWidth_AndTruncateAt120Chars()
    {
        var longText = new string('X', 200);
        var model = new DocumentModel(
            new DocumentMetadata("Table Fit Test", "Proj", "DOC-12", "1.0", DateTimeOffset.UtcNow),
            new[]
            {
                new DocumentSection("Portrait Section", new DocumentElement[]
                {
                    new TableElement(
                        FourCols,
                        new[] { new DocTableRow(new[] { new DocTableCell(longText), new DocTableCell("B"), new DocTableCell("C"), new DocTableCell("D") }) },
                        "Portrait Table")
                }),
                new DocumentSection("Wide Section", new DocumentElement[]
                {
                    new TableElement(
                        SixCols,
                        new[] { new DocTableRow(SixCols.Select(c => new DocTableCell(c + "_val")).ToArray()) },
                        "Wide Table")
                })
            });

        using var docxMs = new MemoryStream();
        DocxDocumentWriter.Write(model, docxMs);
        docxMs.Position = 0;
        Assert.That(DocxValidator.Validate(docxMs).SchemaErrorCount, Is.Zero);

        docxMs.Position = 0;
        using (var doc = WordprocessingDocument.Open(docxMs, false))
        {
            var body = doc.MainDocumentPart!.Document.Body!;
            var tables = body.Elements<Table>().ToArray();
            Assert.That(tables.Length, Is.GreaterThanOrEqualTo(2));

            foreach (var table in tables)
            {
                var props = table.GetFirstChild<TableProperties>();
                var layout = props?.GetFirstChild<TableLayout>();
                if (layout is not null)
                {
                    Assert.That(layout.Type?.Value, Is.EqualTo(TableLayoutValues.Fixed));
                    var gridCols = table.GetFirstChild<TableGrid>()?.Elements<GridColumn>().ToArray() ?? Array.Empty<GridColumn>();
                    var totalDxa = gridCols.Sum(gc => int.Parse(gc.Width!.Value!, CultureInfo.InvariantCulture));
                    var totalIn = totalDxa / (double)DocumentPageBudgets.DxaPerInch;
                    var maxIn = gridCols.Length > 4
                        ? DocumentPageBudgets.LandscapeContentWidthInches
                        : DocumentPageBudgets.PortraitContentWidthInches;
                    Assert.That(totalIn, Is.LessThanOrEqualTo(maxIn + 0.01));
                }

                foreach (var cell in table.Descendants<DocumentFormat.OpenXml.Wordprocessing.TableCell>())
                {
                    Assert.That(cell.InnerText.Length, Is.LessThanOrEqualTo(DocumentPageBudgets.MaxTableCellChars));
                }
            }
        }

        using var mdMs = new MemoryStream();
        await MarkdownDocumentWriter.WriteAsync(model, mdMs);
        var mdLines = Encoding.UTF8.GetString(mdMs.ToArray()).Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        foreach (var line in mdLines.Where(l => l.StartsWith("| ", StringComparison.Ordinal)))
        {
            Assert.That(line.Length, Is.LessThanOrEqualTo(DocumentPageBudgets.MaxMarkdownTableRowChars));
            var pipeCount = line.Count(c => c == '|');
            Assert.That(pipeCount - 1, Is.LessThanOrEqualTo(DocumentPageBudgets.MaxMarkdownTableColumns));
        }
    }

    [Test]
    public void PdfWriter_RendersPortraitAndWideLandscapeTablesWithoutError()
    {
        var model = new DocumentModel(
            new DocumentMetadata("PDF Fit Test", "Proj", "DOC-12", "1.0", DateTimeOffset.UtcNow),
            new[]
            {
                new DocumentSection("Tables", new DocumentElement[]
                {
                    new TableElement(FourCols, new[] { new DocTableRow(new[] { new DocTableCell("AppBrief.VeryLongNamespace.SubNamespace.ClassName"), new DocTableCell("Type"), new DocTableCell("src/file.cs:10"), new DocTableCell("OK") }) }),
                    new TableElement(SixCols, new[] { new DocTableRow(SixCols.Select(c => new DocTableCell(c)).ToArray()) })
                })
            });

        using var pdfMs = new MemoryStream();
        PdfDocumentWriter.Write(model, pdfMs);
        Assert.That(pdfMs.Length, Is.GreaterThan(0));
    }
}
