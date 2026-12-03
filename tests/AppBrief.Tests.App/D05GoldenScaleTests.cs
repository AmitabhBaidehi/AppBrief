using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Writers;
using AppBrief.Pipeline.Engine;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using NUnit.Framework;
using PdfSharp.Pdf.IO;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class D05GoldenScaleTests
{
    private const string ItmSamplePath = @"E:\Projects\ITM_Tracker";

    [Test]
    public async Task GenerateD05_OnItmTracker_Meets16SectionGoldenAndHardBudgets()
    {
        if (!Directory.Exists(ItmSamplePath))
        {
            Assert.Ignore($"Scale fixture not found at {ItmSamplePath}");
            return;
        }

        var root = Path.Combine(Path.GetTempPath(), "AppBrief-D05-Golden-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var ws = new WorkspaceService();
            var layout = ws.CreateWorkspace(root, "ITM_Tracker", null, new[] { ItmSamplePath });
            using var host = new PipelineRunHost(workspace: ws, diagramArtifacts: new DiagramArtifactService());
            var plan = host.CreatePlan(new RunRequest(root, "ITM_Tracker", ItmSamplePath, null, null, SelectedDocumentIds: new HashSet<int> { 12 }));
            var pause = new PipelinePauseTokenSource();
            await host.ExecuteAsync(plan, new NoopReporter(), pause, CancellationToken.None).ConfigureAwait(false);

            var revDir = Path.Combine(layout.OutputsDirectory, "1.0");
            var docxPath = Directory.GetFiles(revDir, "*Low-Level_Design*.docx").Single();
            var pdfPath = Path.ChangeExtension(docxPath, ".pdf");
            var mdPath = Path.ChangeExtension(docxPath, ".md");

            using var pdf = PdfReader.Open(pdfPath, PdfDocumentOpenMode.Import);
            var mdBytes = new FileInfo(mdPath).Length;
            var mdText = await File.ReadAllTextAsync(mdPath).ConfigureAwait(false);

            await TestContext.Out.WriteLineAsync($"D05 PDF pages: {pdf.PageCount} (budget <= {DocumentPageBudgets.D05MaxPdfPages})").ConfigureAwait(false);
            await TestContext.Out.WriteLineAsync($"D05 MD size: {mdBytes:N0} bytes (budget <= {DocumentPageBudgets.D05MaxMarkdownBytes:N0})").ConfigureAwait(false);

            foreach (var sec in LldBlueprintBuilder.ExpectedSectionTitles)
            {
                Assert.That(mdText, Does.Contain($"## {sec}"), $"Missing section {sec}");
                await TestContext.Out.WriteLineAsync($"  Section '{sec}': {CountMarkdownTableRows(mdText, "## " + sec)} table row(s)").ConfigureAwait(false);
            }

            // No empty headings
            var lines = mdText.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
            for (var i = 0; i < lines.Length; i++)
            {
                if (!lines[i].StartsWith("## ", StringComparison.Ordinal) && !lines[i].StartsWith("### ", StringComparison.Ordinal)) continue;
                var hasContent = false;
                for (var j = i + 1; j < lines.Length; j++)
                {
                    if (lines[j].StartsWith("## ", StringComparison.Ordinal)) break;
                    if (!string.IsNullOrWhiteSpace(lines[j])) { hasContent = true; break; }
                }
                Assert.That(hasContent, Is.True, $"Empty heading detected: {lines[i]}");
            }

            // Check >= 3 workflows with >= 6 steps each and one being ActionRouter/status-update
            var wfMatches = Regex.Matches(mdText, @"### 8\.(\d+)\s+([^\r\n]+)");
            await TestContext.Out.WriteLineAsync($"Workflows count: {wfMatches.Count}").ConfigureAwait(false);
            Assert.That(wfMatches.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(mdText, Does.Contain("ActionRouter").Or.Contain("UpdateStatus"));
            foreach (Match wm in wfMatches)
            {
                var start = wm.Index;
                var next = mdText.IndexOf("\n### 8.", start + 5, StringComparison.Ordinal);
                if (next < 0) next = mdText.IndexOf("\n## 9.", start + 5, StringComparison.Ordinal);
                var slice = next > 0 ? mdText[start..next] : mdText[start..];
                var stepCount = Regex.Count(slice, @"^(?:\*\*\[[A-Za-z]+\]\*\*\s+)?\d+\.\s+", RegexOptions.Multiline);
                await TestContext.Out.WriteLineAsync($"  Workflow 8.{wm.Groups[1].Value} '{wm.Groups[2].Value}': {stepCount} steps").ConfigureAwait(false);
                Assert.That(stepCount, Is.GreaterThanOrEqualTo(6));
            }

            // Print 10 translated rules from D05
            var brMatches = Regex.Matches(mdText, @"\| BR-\d+ \|[^\r\n]+");
            await TestContext.Out.WriteLineAsync("--- Sample Translated Rules (up to 10) ---").ConfigureAwait(false);
            foreach (Match bm in brMatches.Take(10))
            {
                await TestContext.Out.WriteLineAsync(bm.Value).ConfigureAwait(false);
                Assert.That(bm.Value, Does.Not.Contain("GuardCondition:"));
            }

            // Technical debt contains consistency findings
            Assert.That(mdText, Does.Contain("CONS-"));

            // Table row cap & width
            using (var docx = WordprocessingDocument.Open(docxPath, false))
            {
                var body = docx.MainDocumentPart!.Document.Body!;
                foreach (var table in body.Elements<Table>())
                {
                    var rows = table.Elements<TableRow>().Count() - 1;
                    Assert.That(rows, Is.LessThanOrEqualTo(HldBuildContext.DefaultMaxBodyRows));
                }
            }

            Assert.That(mdText, Does.Not.Contain("data:image"));
            Assert.That(mdText, Does.Not.Contain("<img"));
            Assert.That(pdf.PageCount, Is.LessThanOrEqualTo(DocumentPageBudgets.D05MaxPdfPages), "D05 PDF exceeded 18-page budget.");
            Assert.That(mdBytes, Is.LessThanOrEqualTo(DocumentPageBudgets.D05MaxMarkdownBytes), "D05 MD exceeded 300 KB budget.");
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
        return Math.Max(0, lines.Length - 2);
    }

    private sealed class NoopReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) => _ = snapshot;
    }
}
