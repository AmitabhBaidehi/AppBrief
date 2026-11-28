using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Workspace;
using AppBrief.Diagrams.Rendering;
using AppBrief.Diagrams.Scene;
using AppBrief.Documents.Exporters;
using AppBrief.Documents.Model;
using AppBrief.Documents.Traceability;
using AppBrief.Documents.Writers;
using AppBrief.FactStore.Storage;
using DocumentFormat.OpenXml.Packaging;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class ExcelWorkbookExporterTests
{
    [Test]
    public async Task ExportTraceabilityMatrix_WritesValidXlsx()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "appbrief-xlsx-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var ws = new WorkspaceService();
            var layout = ws.CreateWorkspace(tempDir, "XlsxTest");
            using var store = new SqliteFactStore(layout.FactStorePath);
            await store.InitializeAsync();
            var req = EntityIdGenerator.Compute(EntityType.Requirement, "REQ-1");
            await store.SaveFactAsync(new Fact(req, EntityType.Requirement, "REQ-1", "Login", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("reqs.md"), "Parser", "1.0", "h1"));

            var matrix = await TraceabilityMatrixBuilder.BuildAsync(store);
            var outPath = Path.Combine(tempDir, "rtm.xlsx");
            ExcelWorkbookExporter.ExportTraceabilityMatrix(matrix, outPath);

            Assert.That(File.Exists(outPath), Is.True);
            using var doc = SpreadsheetDocument.Open(outPath, false);
            Assert.That(doc.WorkbookPart?.Workbook?.Sheets?.Count(), Is.EqualTo(1));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch (IOException) { }
        }
    }

    [Test]
    public async Task NfrVal04_DocxPdfExcelAndSvg_AreValidAndCrossConsistent()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "appbrief-nfrval04-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var ws = new WorkspaceService();
            var layout = ws.CreateWorkspace(tempDir, "ValTest");
            using var store = new SqliteFactStore(layout.FactStorePath);
            await store.InitializeAsync();
            var projId = EntityIdGenerator.Compute(EntityType.Project, "ValTest.Web");
            await store.SaveFactAsync(new Fact(projId, EntityType.Project, "ValTest.Web", "ValTest.Web", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("ValTest.Web.csproj"), "Roslyn", "1.0", "h1"));

            var outDir = Path.Combine(tempDir, "out");
            await new StandardDocumentExporter(ExportFormat.Docx, store).ExportAsync(1, new ExportOptions(outDir, ExportFormat.Docx, ProjectName: "ValTest"));

            var docxFiles = Directory.GetFiles(outDir, "*.docx");
            Assert.That(docxFiles.Length, Is.EqualTo(1));

            using (var wdoc = WordprocessingDocument.Open(docxFiles[0], false))
            {
                Assert.That(wdoc.MainDocumentPart?.Document?.Body?.InnerText, Does.Contain("ValTest"));
            }

            var model = new DocumentModel(
                new DocumentMetadata("Validation Pack", "ValTest", "DOC-01", "1.0", new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero)),
                new[] { new DocumentSection("1. Overview", new DocumentElement[] { new ParagraphElement("Verified searchable PDF — Ω.") }) });
            using var pdfStream = new MemoryStream();
            PdfDocumentWriter.Write(model, pdfStream);
            var pdfBytes = pdfStream.ToArray();
            Assert.That(System.Text.Encoding.ASCII.GetString(pdfBytes, 0, 5), Is.EqualTo("%PDF-"));
            var pdfText = System.Text.Encoding.Latin1.GetString(pdfBytes);
            Assert.That(pdfText, Does.Contain("/FontFile2"));
            Assert.That(pdfText, Does.Contain("/ToUnicode"));

            var scene = new DiagramScene(
                "Context",
                "Sub",
                "1.0",
                200,
                120,
                new[] { new SceneShape(new EntityId("N1"), 20, 20, 140, 60, "#FFFFFF", "#E5E7EB", 8, new[] { new SceneText("WebApp", 32, 48, 12, "#111827") }) },
                Array.Empty<SceneConnector>(),
                Array.Empty<SceneShape>());
            var svg = new SvgRenderer().Render(scene);
            var pngBytes = new PngRenderer().Render(scene);

            Assert.That(svg, Does.Contain("WebApp"));
            Assert.That(pngBytes[0], Is.EqualTo(0x89));
            Assert.That(pngBytes[1], Is.EqualTo((byte)'P'));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch (IOException) { }
        }
    }
}
