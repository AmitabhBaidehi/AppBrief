using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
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
using AppBrief.Pipeline.Engine;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using NUnit.Framework;
using PdfSharp.Pdf.IO;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class D04GoldenScaleTests
{
    private const string ItmSamplePath = @"E:\Projects\ITM_Tracker";

    [Test]
    public async Task GenerateD04_OnItmTracker_Meets15SectionGoldenAndHardBudgets()
    {
        if (!Directory.Exists(ItmSamplePath))
        {
            Assert.Ignore($"Scale fixture not found at {ItmSamplePath}");
            return;
        }

        var root = Path.Combine(Path.GetTempPath(), "AppBrief-D04-Golden-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var ws = new WorkspaceService();
            var layout = ws.CreateWorkspace(root, "ITM_Tracker", null, new[] { ItmSamplePath });
            using var host = new PipelineRunHost(workspace: ws, diagramArtifacts: new DiagramArtifactService());
            var plan = host.CreatePlan(new RunRequest(root, "ITM_Tracker", ItmSamplePath, null, null, SelectedDocumentIds: new HashSet<int> { 11 }));
            var pause = new PipelinePauseTokenSource();
            await host.ExecuteAsync(plan, new NoopReporter(), pause, CancellationToken.None).ConfigureAwait(false);

            var revDir = Path.Combine(layout.OutputsDirectory, "1.0");
            var docxPath = Directory.GetFiles(revDir, "*High-Level_Design*.docx").Single();
            var pdfPath = Path.ChangeExtension(docxPath, ".pdf");
            var mdPath = Path.ChangeExtension(docxPath, ".md");

            using var pdf = PdfReader.Open(pdfPath, PdfDocumentOpenMode.Import);
            var mdBytes = new FileInfo(mdPath).Length;
            var mdText = await File.ReadAllTextAsync(mdPath).ConfigureAwait(false);

            await TestContext.Out.WriteLineAsync($"D04 PDF pages: {pdf.PageCount} (budget <= {DocumentPageBudgets.D04MaxPdfPages})").ConfigureAwait(false);
            await TestContext.Out.WriteLineAsync($"D04 MD size: {mdBytes:N0} bytes (budget <= {DocumentPageBudgets.D04MaxMarkdownBytes:N0})").ConfigureAwait(false);

            // Check 15 sections
            var expectedSections = HldBlueprintBuilder.CreateBlueprint().Select(b => b.Title).ToArray();
            foreach (var sec in expectedSections)
            {
                Assert.That(mdText, Does.Contain($"## {sec}"), $"Missing section {sec}");
            }

            // Section row counts
            using (var docx = WordprocessingDocument.Open(docxPath, false))
            {
                var body = docx.MainDocumentPart!.Document.Body!;
                foreach (var table in body.Elements<Table>())
                {
                    var rows = table.Elements<TableRow>().Count() - 1;
                    Assert.That(rows, Is.LessThanOrEqualTo(HldBuildContext.DefaultMaxBodyRows), "Body table exceeded 25 rows.");

                    var layoutProp = table.GetFirstChild<TableProperties>()?.GetFirstChild<TableLayout>();
                    if (layoutProp?.Type?.Value == TableLayoutValues.Fixed)
                    {
                        var cols = table.GetFirstChild<TableGrid>()?.Elements<GridColumn>().ToArray() ?? Array.Empty<GridColumn>();
                        var wIn = cols.Sum(c => int.Parse(c.Width!.Value!, CultureInfo.InvariantCulture)) / (double)DocumentPageBudgets.DxaPerInch;
                        var limitIn = cols.Length > 4 ? DocumentPageBudgets.LandscapeContentWidthInches : DocumentPageBudgets.PortraitContentWidthInches;
                        Assert.That(wIn, Is.LessThanOrEqualTo(limitIn + 0.01));
                    }
                }
            }

            // Business Capabilities >= 6 rows & Data Architecture >= 6 domains
            var capRows = CountMarkdownTableRows(mdText, "## 3. Business Capabilities");
            var dataRows = CountMarkdownTableRows(mdText, "## 9. Data Architecture");
            await TestContext.Out.WriteLineAsync($"Business Capabilities rows: {capRows}; Data Architecture domain rows: {dataRows}").ConfigureAwait(false);
            Assert.That(capRows, Is.GreaterThanOrEqualTo(6));
            Assert.That(dataRows, Is.GreaterThanOrEqualTo(6));

            // Report section list with row counts
            foreach (var sec in expectedSections)
            {
                await TestContext.Out.WriteLineAsync($"  Section '{sec}': {CountMarkdownTableRows(mdText, "## " + sec)} table row(s)").ConfigureAwait(false);
            }

            // Report R1-R8
            foreach (var rId in new[] { "R1", "R2", "R3", "R4", "R5", "R6", "R7", "R8" })
            {
                var found = mdText.Contains($"[{rId} ", StringComparison.Ordinal);
                await TestContext.Out.WriteLineAsync($"  Risk {rId}: {(found ? "YES" : "NO")}").ConfigureAwait(false);
                if (rId != "R7")
                {
                    Assert.That(found, Is.True, $"Expected risk {rId} on ITM_Tracker.");
                }
            }

            // Print first 15 lines of Risks table
            var riskIdx = mdText.IndexOf("## 13. Architecture Risks", StringComparison.Ordinal);
            if (riskIdx >= 0)
            {
                var riskLines = mdText[riskIdx..].Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.StartsWith("| ", StringComparison.Ordinal)).Take(15);
                await TestContext.Out.WriteLineAsync("--- D04 Risks Table (first 15 lines) ---").ConfigureAwait(false);
                foreach (var rl in riskLines) await TestContext.Out.WriteLineAsync(rl).ConfigureAwait(false);
                await TestContext.Out.WriteLineAsync("--- End D04 Risks Table ---").ConfigureAwait(false);
            }

            // Print one Mermaid block
            var mermaidMatch = Regex.Match(mdText, @"```mermaid\r?\n([\s\S]*?)\r?\n```");
            if (mermaidMatch.Success)
            {
                await TestContext.Out.WriteLineAsync("--- Sample Mermaid Block ---").ConfigureAwait(false);
                await TestContext.Out.WriteLineAsync(mermaidMatch.Value).ConfigureAwait(false);
                await TestContext.Out.WriteLineAsync("--- End Sample Mermaid Block ---").ConfigureAwait(false);
            }

            // Hygiene & Hard Budgets
            Assert.That(mdText, Does.Not.Contain("data:image"));
            Assert.That(mdText, Does.Not.Contain("<img"));
            Assert.That(mdText, Does.Not.Contain("\\obj\\"));
            Assert.That(mdText, Does.Not.Contain("\\bin\\"));
            Assert.That(mdText, Does.Not.Contain("PackageTmp"));
            Assert.That(pdf.PageCount, Is.LessThanOrEqualTo(DocumentPageBudgets.D04MaxPdfPages), "D04 PDF exceeded 12-page budget.");
            Assert.That(mdBytes, Is.LessThanOrEqualTo(DocumentPageBudgets.D04MaxMarkdownBytes), "D04 MD exceeded 300 KB budget.");
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    private static int CountMarkdownTableRows(string md, string sectionHeader)
    {
        var idx = md.IndexOf(sectionHeader, StringComparison.Ordinal);
        if (idx < 0) return 0;
        var nextSec = md.IndexOf("\n## ", idx + sectionHeader.Length, StringComparison.Ordinal);
        var slice = nextSec > 0 ? md[idx..nextSec] : md[idx..];
        var lines = slice.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.StartsWith("| ", StringComparison.Ordinal)).ToArray();
        return Math.Max(0, lines.Length - 2); // exclude header + separator
    }

    private sealed class NoopReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) => _ = snapshot;
    }
}
