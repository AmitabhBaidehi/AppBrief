using System.IO.Compression;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Stages;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Progress;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class SuppliedDocumentParsingTests
{
    [Test]
    public async Task Stage_ParsesMarkdownDocxAndVsdx_IntoFactStore_AndMasksSecrets()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "appbrief-supplied-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var ws = new WorkspaceService();
            var layout = ws.CreateWorkspace(tempDir, "SuppliedTest");

            var mdPath = Path.Combine(layout.InputsDirectory, "reqs.md");
            await File.WriteAllTextAsync(mdPath, "# Requirements\nFR-01 User login\nPassword=SuperSecretValue123!\n");

            var docxPath = Path.Combine(layout.InputsDirectory, "notes.docx");
            using (var doc = WordprocessingDocument.Create(docxPath, WordprocessingDocumentType.Document))
            {
                var main = doc.AddMainDocumentPart();
                main.Document = new Document(new Body(new Paragraph(new Run(new Text("Architecture overview from supplied DOCX.")))));
            }

            var vsdxPath = Path.Combine(layout.InputsDirectory, "flow.vsdx");
            using (var ms = new MemoryStream())
            {
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
                {
                    var entry = zip.CreateEntry("visio/pages/page1.xml");
                    using var entryStream = await entry.OpenAsync();
                    using var writer = new StreamWriter(entryStream);
                    await writer.WriteAsync("<PageContents><Shapes><Shape><Text>Order Checkout Flow</Text></Shape></Shapes></PageContents>");
                }
                await File.WriteAllBytesAsync(vsdxPath, ms.ToArray());
            }

            var entries = new[]
            {
                new SuppliedDocumentEntry(Guid.NewGuid(), "reqs.md", "inputs/reqs.md", new FileInfo(mdPath).Length, SuppliedDocumentType.RequirementDocument),
                new SuppliedDocumentEntry(Guid.NewGuid(), "notes.docx", "inputs/notes.docx", new FileInfo(docxPath).Length, SuppliedDocumentType.DesignNote),
                new SuppliedDocumentEntry(Guid.NewGuid(), "flow.vsdx", "inputs/flow.vsdx", new FileInfo(vsdxPath).Length, SuppliedDocumentType.FlowDiagram),
            };

            using var store = new SqliteFactStore(layout.FactStorePath);
            await store.InitializeAsync();
            await using var ledger = new SqliteCoverageLedger(layout.FactStorePath);
            await ledger.InitializeAsync();
            var stage = new SuppliedDocumentParsingStage(store, ledger, layout.RootDirectory, entries);
            var reporter = new PipelineProgressReporter();

            var units = await stage.GetWorkUnitsAsync();
            Assert.That(units.Count, Is.EqualTo(3));
            foreach (var u in units)
            {
                var res = await stage.ExecuteUnitAsync(u, reporter);
                Assert.That(res.Status, Is.EqualTo(AppBrief.Contracts.Pipeline.WorkStatus.Done));
            }

            var docs = new List<Fact>();
            await foreach (var f in store.QueryByTypeAsync(EntityType.Document)) docs.Add(f);
            var reqs = new List<Fact>();
            await foreach (var f in store.QueryByTypeAsync(EntityType.Requirement)) reqs.Add(f);

            Assert.That(docs.Count, Is.EqualTo(3));
            Assert.That(reqs.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(reqs.All(r => !(r.DisplayDataJson ?? string.Empty).Contains("SuperSecretValue123!", StringComparison.Ordinal)), Is.True);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch (IOException) { }
        }
    }
}
