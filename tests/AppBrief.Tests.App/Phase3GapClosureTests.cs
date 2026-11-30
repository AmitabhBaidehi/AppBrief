using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AppBrief.App;
using AppBrief.App.Services;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Ingestion;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class Phase3GapClosureTests
{
    private sealed class FakeOcrEngine : IOcrEngine
    {
        public Task<string> RecognizeTextAsync(string filePath, CancellationToken cancellationToken = default) =>
            Task.FromResult("Login -> ValidateUser\nIsValid?\nServer=localhost;Password=super-secret-value;");
    }

    private sealed class FakeVisionExtractor : IVisionDiagramExtractor
    {
        public Task<IReadOnlyList<VisionProposedElement>> ExtractElementsAsync(
            string imagePath,
            string? ocrText,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<VisionProposedElement>>(new[]
            {
                new VisionProposedElement("V-01", "Node", "SubmitOrder", IsConfirmedByUser: true),
                new VisionProposedElement("V-02", "Edge", "SubmitOrder -> SaveOrder", IsConfirmedByUser: true)
            });
    }

    [Test]
    public async Task SuppliedMediaIngestionService_FlagsAllOcrAndVisionProposalsAsUnconfirmed()
    {
        var ocrOnly = new SuppliedMediaIngestionService(new FakeOcrEngine());
        var ocrGate = await ocrOnly.IngestAsync("scan.png");
        Assert.That(ocrGate.ConfidenceLevel, Is.EqualTo(Confidence.NeedsReview));
        Assert.That(ocrGate.Proposals.Count, Is.EqualTo(3));
        Assert.That(ocrGate.GetApprovedItems(), Is.Empty);
        Assert.That(ocrGate.Proposals[2].Label, Does.Not.Contain("super-secret-value"));

        var visionService = new SuppliedMediaIngestionService(new FakeOcrEngine(), new FakeVisionExtractor());
        var visionGate = await visionService.IngestAsync("flow.png");
        Assert.That(visionGate.Proposals.Count, Is.EqualTo(2));
        Assert.That(visionGate.GetApprovedItems(), Is.Empty, "Even if vision extractor returns confirmed=true, gate must reset until user confirms.");

        visionGate.Confirm("V-01");
        Assert.That(visionGate.GetApprovedItems().Count, Is.EqualTo(1));
    }

    private static readonly string[] SampleArgs = { "--project", @"C:\Work\ProjA", "--source", @"C:\Src\AppA" };

    [Test]
    public void StartupArgumentsParser_ParsesProjectAndSourceFlags()
    {
        var parsed = StartupArgumentsParser.Parse(SampleArgs);
        Assert.That(parsed.ProjectFolder, Is.EqualTo(@"C:\Work\ProjA"));
        Assert.That(parsed.SourceFolder, Is.EqualTo(@"C:\Src\AppA"));
    }

    [Test]
    public async Task DocumentWorkspaceTools_PersistsCommentsAuditTrailRunHistoryAndProfileIo()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"appbrief-tools-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var tools = new DocumentWorkspaceTools(tempDir);
            await tools.AddReviewCommentAsync("D01", "Overview", "Alice", "Check password=secret-pass in note.");
            var comments = await tools.LoadReviewCommentsAsync();
            Assert.That(comments.Count, Is.EqualTo(1));
            Assert.That(comments[0].CommentText, Does.Not.Contain("secret-pass"));

            await tools.RecordRunHistoryAsync(new RunHistoryEntry("run-1", DateTimeOffset.UtcNow, 12.5, "Succeeded", 98.5));
            var history = await tools.LoadRunHistoryAsync();
            Assert.That(history.Count, Is.EqualTo(1));
            Assert.That(history[0].RunId, Is.EqualTo("run-1"));

            var audit = await tools.LoadAuditTrailAsync();
            Assert.That(audit.Count, Is.EqualTo(1));
            Assert.That(audit[0].Action, Is.EqualTo("AddReviewComment"));

            var profilePath = Path.Combine(tempDir, "branding.json");
            await DocumentWorkspaceTools.ExportProfileAsync(profilePath, new Dictionary<string, string> { ["Org"] = "Contoso" });
            var loaded = await DocumentWorkspaceTools.ImportProfileAsync<Dictionary<string, string>>(profilePath);
            Assert.That(loaded?["Org"], Is.EqualTo("Contoso"));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public void UninstallScript_RemovesInstallFolderWithoutTouchingWorkspaces()
    {
        var root = Path.Combine(Path.GetTempPath(), $"appbrief-uninst-{Guid.NewGuid():N}");
        var installDir = Path.Combine(root, "install");
        var workspaceDir = Path.Combine(root, "workspace");
        Directory.CreateDirectory(installDir);
        Directory.CreateDirectory(workspaceDir);
        File.WriteAllText(Path.Combine(installDir, "dummy.exe"), "bin");
        File.WriteAllText(Path.Combine(workspaceDir, "appbrief.json"), "{}");

        try
        {
            var repoRoot = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", ".."));
            var script = Path.Combine(repoRoot, "tools", "uninstall-per-user.ps1");
            var psi = new ProcessStartInfo("powershell", $"-NoProfile -ExecutionPolicy Bypass -File \"{script}\" -InstallRoot \"{installDir}\"")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            using var proc = Process.Start(psi)!;
            proc.WaitForExit(15000);
            Assert.That(proc.ExitCode, Is.EqualTo(0));
            Assert.That(Directory.Exists(installDir), Is.False);
            Assert.That(File.Exists(Path.Combine(workspaceDir, "appbrief.json")), Is.True);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
