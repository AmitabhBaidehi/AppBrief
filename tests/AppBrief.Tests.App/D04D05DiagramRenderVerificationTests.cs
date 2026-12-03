using System.Globalization;
using System.IO;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Providers;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Writers;
using AppBrief.FactStore.Storage;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using NUnit.Framework;
using PdfSharp.Pdf.IO;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class D04D05DiagramRenderVerificationTests
{
    private const string ItmSamplePath = @"E:\Projects\ITM_Tracker";
    private static readonly char[] WordSeparators = [' ', '\r', '\n'];

    [Test]
    public async Task GenerateD04AndD05_OnScaleFixtureOrItm_AllDiagramsFitAndStayAbove7Pt()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-D04D05-Scale-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            string dbPath;
            string sourceLabel;
            if (Directory.Exists(ItmSamplePath))
            {
                sourceLabel = ItmSamplePath;
                var ws = new WorkspaceService();
                var layout = ws.CreateWorkspace(root, "ITM_Tracker", null, new[] { ItmSamplePath });
                using var host = new PipelineRunHost(workspace: ws, diagramArtifacts: new DiagramArtifactService());
                using var vm = new LiveRunViewModel(host, new ImmediateDispatcher(), new AutoConfirm(), TimeProvider.System);
                await vm.StartAsync(new RunRequest(root, "ITM_Tracker", ItmSamplePath, null, null)).ConfigureAwait(false);
                dbPath = layout.FactStorePath;
            }
            else
            {
                sourceLabel = "synthetic-scale-fixture";
                dbPath = Path.Combine(root, "facts.db");
                await PopulateSyntheticScaleStoreAsync(dbPath).ConfigureAwait(false);
            }

            await using var store = new SqliteFactStore(dbPath);
            await store.InitializeAsync();
            var totalFacts = 0;
            foreach (var t in Enum.GetValues<EntityType>())
            {
                await foreach (var _ in store.QueryByTypeAsync(t, CancellationToken.None))
                {
                    totalFacts++;
                }
            }
            await TestContext.Out.WriteLineAsync($"Scale source: {sourceLabel} (total facts: {totalFacts})").ConfigureAwait(false);

            var runtime = new ProviderRuntime(
                new NullProvider(),
                new ProviderStatus(ProcessingMode.LocalOnly, DataClassification.Synthetic, "none", "deterministic-only", 4000));
            var artifacts = new DiagramArtifactService();
            var outDir = Path.Combine(root, "out");

            foreach (var docNum in new[] { 11, 12 })
            {
                var producer = new MultiSectionAiDocumentProducer(docNum, store, "ITM_Review", "proj-itm", root, runtime, diagramArtifacts: artifacts);
                var paths = await producer.ProduceAsync(outDir, CancellationToken.None);
                var docxPath = paths[0];
                var pdfPath = Path.ChangeExtension(docxPath, ".pdf");
                var mdPath = Path.ChangeExtension(docxPath, ".md");

                using var pdf = PdfReader.Open(pdfPath, PdfDocumentOpenMode.Import);
                var maxPages = docNum == 11 ? DocumentPageBudgets.D04MaxPdfPages : DocumentPageBudgets.D05MaxPdfPages;
                await TestContext.Out.WriteLineAsync($"D{(docNum == 11 ? "04" : "05")} PDF pages: {pdf.PageCount} (budget <= {maxPages})").ConfigureAwait(false);
                Assert.That(pdf.PageCount, Is.LessThanOrEqualTo(maxPages), $"D{(docNum == 11 ? "04" : "05")} PDF exceeded page budget.");

                var mdBytes = new FileInfo(mdPath).Length;
                var docxBytes = new FileInfo(docxPath).Length;
                var pdfBytes = new FileInfo(pdfPath).Length;
                var docLabel = docNum == 11 ? "D04" : "D05";
                await TestContext.Out.WriteLineAsync($"{docLabel} sizes — MD: {mdBytes:N0} B, DOCX: {docxBytes:N0} B, PDF: {pdfBytes:N0} B").ConfigureAwait(false);
                Assert.That(mdBytes, Is.LessThan(1_500_000), "Markdown output must be < 1.5 MB.");
                var mdText = await File.ReadAllTextAsync(mdPath).ConfigureAwait(false);
                Assert.That(mdText, Does.Not.Contain("data:image"));
                Assert.That(mdText, Does.Not.Contain("<img"));

                var mermaidMatches = System.Text.RegularExpressions.Regex.Matches(mdText, @"```mermaid\r?\n([\s\S]*?)\r?\n```");
                var byType = mermaidMatches.Select(m => m.Groups[1].Value.TrimStart().Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "unknown")
                    .GroupBy(k => k)
                    .Select(g => $"{g.Key}={g.Count()}");
                await TestContext.Out.WriteLineAsync($"{docLabel} Mermaid blocks ({mermaidMatches.Count}): {string.Join(", ", byType)}").ConfigureAwait(false);
                if (docNum == 12 && mermaidMatches.Count > 0)
                {
                    await TestContext.Out.WriteLineAsync("--- Sample Mermaid Block ---").ConfigureAwait(false);
                    await TestContext.Out.WriteLineAsync(mermaidMatches[0].Value).ConfigureAwait(false);
                    await TestContext.Out.WriteLineAsync("--- End Sample Mermaid Block ---").ConfigureAwait(false);
                }
                if (docNum == 12)
                {
                    var brIdx = mdText.IndexOf("## Business rules", StringComparison.OrdinalIgnoreCase);
                    if (brIdx >= 0)
                    {
                        var brLines = mdText[brIdx..].Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.StartsWith("| ", StringComparison.Ordinal)).Take(15);
                        await TestContext.Out.WriteLineAsync("--- D05 Business rules (first 15 lines) ---").ConfigureAwait(false);
                        foreach (var bl in brLines) await TestContext.Out.WriteLineAsync(bl).ConfigureAwait(false);
                        await TestContext.Out.WriteLineAsync("--- End D05 Business rules ---").ConfigureAwait(false);
                    }
                }

                using var docx = WordprocessingDocument.Open(docxPath, false);
                var body = docx.MainDocumentPart!.Document.Body!;
                var legendText = ExtractLegendText(body);
                await TestContext.Out.WriteLineAsync($"  Legend: {legendText}").ConfigureAwait(false);

                var maxTableWidthIn = 0.0;
                var landscapeTables = new List<string>();
                foreach (var table in body.Elements<Table>())
                {
                    var layout = table.GetFirstChild<TableProperties>()?.GetFirstChild<TableLayout>();
                    if (layout?.Type?.Value == TableLayoutValues.Fixed)
                    {
                        var cols = table.GetFirstChild<TableGrid>()?.Elements<GridColumn>().ToArray() ?? Array.Empty<GridColumn>();
                        var wIn = cols.Sum(c => int.Parse(c.Width!.Value!, CultureInfo.InvariantCulture)) / (double)DocumentPageBudgets.DxaPerInch;
                        if (wIn > maxTableWidthIn) maxTableWidthIn = wIn;
                        var limitIn = cols.Length > 4 ? DocumentPageBudgets.LandscapeContentWidthInches : DocumentPageBudgets.PortraitContentWidthInches;
                        Assert.That(wIn, Is.LessThanOrEqualTo(limitIn + 0.01));
                        if (cols.Length > 4)
                        {
                            var headers = string.Join(" | ", table.Elements<TableRow>().FirstOrDefault()?.Elements<TableCell>().Select(c => c.InnerText) ?? Array.Empty<string>());
                            landscapeTables.Add($"{cols.Length} cols ({headers})");
                        }
                    }
                }
                await TestContext.Out.WriteLineAsync($"{docLabel} max table width: {maxTableWidthIn:F2}in; landscape tables: {(landscapeTables.Count == 0 ? "none" : string.Join("; ", landscapeTables))}").ConfigureAwait(false);

                var extents = body.Descendants<DW.Extent>().ToArray();
                if (docNum == 11)
                {
                    Assert.That(extents, Is.Not.Empty);
                }
                foreach (var ext in extents)
                {
                    var wIn = (ext.Cx?.Value ?? 0) / 914400.0;
                    var hIn = (ext.Cy?.Value ?? 0) / 914400.0;
                    var props = ext.Parent?.Descendants<DW.DocProperties>().FirstOrDefault();
                    var desc = props?.Description?.Value ?? props?.Name?.Value ?? "Diagram";
                    await TestContext.Out.WriteLineAsync($"  Diagram '{desc}': {wIn:F2}in x {hIn:F2}in").ConfigureAwait(false);
                    Assert.That(wIn, Is.LessThanOrEqualTo(6.46));
                    Assert.That(hIn, Is.LessThanOrEqualTo(8.51));
                }
            }
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    private static string ExtractLegendText(Body body)
    {
        var tables = body.Elements<Table>().ToArray();
        var legendTable = tables.FirstOrDefault(t => t.InnerText.Contains("CONFIRMED", StringComparison.Ordinal) && t.InnerText.Contains("EvidenceBased", StringComparison.Ordinal));
        return legendTable is null
            ? "MISSING"
            : string.Join(" | ", legendTable.Elements<TableRow>().Skip(1).Select(r =>
                string.Join(": ", r.Elements<TableCell>().Select(c => c.InnerText))));
    }

    private static async Task PopulateSyntheticScaleStoreAsync(string dbPath)
    {
        await using var store = new SqliteFactStore(dbPath);
        await store.InitializeAsync();
        var batch = new List<(Fact, IEnumerable<Relationship>?)>();
        var pNames = new[] { "ITM.Web", "ITM.Business", "ITM.Data", "ITM.Common" };
        var pFacts = pNames.Select(n => MakeFact(EntityType.Project, n, n, $"{n}/{n}.csproj")).ToArray();
        foreach (var p in pFacts) batch.Add((p, null));
        for (var i = 0; i < 330; i++) batch.Add((MakeFact(EntityType.Type, $"ITM.Models.Type{i:D3}", $"Type{i:D3}", $"ITM.Business/Type{i:D3}.cs"), null));
        for (var i = 0; i < 57; i++) batch.Add((MakeFact(EntityType.Table, $"dbo.Table{i:D2}", $"Table{i:D2}", "db"), null));
        for (var i = 0; i < 140; i++) batch.Add((MakeFact(EntityType.Procedure, $"dbo.Proc{i:D3}", $"Proc{i:D3}", "db"), null));
        batch.Add((MakeFact(EntityType.View, "dbo.View01", "View01", "db"), null));
        for (var i = 0; i < 105; i++) batch.Add((MakeFact(EntityType.Integration, $"ITM.Web:data:Page{i}.aspx.cs:10:Table{i % 57}", "SqlCommand:SELECT", $"ITM.Web/Page{i}.aspx.cs"), null));
        batch.Add((MakeFact(EntityType.Integration, "ITM.Web:ext:A.cs:10:Mail:SmtpClient", "Mail:SmtpClient", "ITM.Web/A.cs"), null));
        batch.Add((MakeFact(EntityType.Integration, "ITM.Web:ext:B.cs:20:Mail:SmtpClient", "Mail:SmtpClient", "ITM.Web/B.cs"), null));
        for (var i = 0; i < 5360; i++) batch.Add((MakeFact(EntityType.Member, $"ITM.Business.Type{i % 330:D3}.M{i}", $"M{i}", $"ITM.Business/Type{i % 330:D3}.cs"), null));
        foreach (var (f, r) in batch) await store.SaveFactAsync(f, r).ConfigureAwait(false);
    }

    private static Fact MakeFact(EntityType type, string key, string name, string filePath) =>
        new(
            EntityIdGenerator.Compute(type, key),
            type,
            key,
            name,
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: filePath, LineNumber: 10),
            "TestExtractor",
            "1.0",
            "h");

    private sealed class NullProvider : ITextGenerationProvider
    {
        public ProviderCapabilities GetCapabilities() => new(false, true, true, 4000, 1000, "none", "deterministic-only");
        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new GenerationResult(false, null, "NO_PROVIDER_AVAILABLE", "No AI provider in deterministic verification.", null, null, null, "none", "deterministic-only"));
    }

    private sealed class ImmediateDispatcher : IUiDispatcher
    {
        public void Invoke(Action action) => action();
    }

    private sealed class AutoConfirm : IConfirmationService
    {
        public bool Confirm(string title, string message) => true;
        public Task<bool> ConfirmAsync(string title, string message, CancellationToken cancellationToken = default) => Task.FromResult(true);
    }
}
