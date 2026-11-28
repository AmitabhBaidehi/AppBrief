using AppBrief.Contracts.Facts;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Exporters;
using AppBrief.Documents.Traceability;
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
}
