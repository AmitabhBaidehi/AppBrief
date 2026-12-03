using System.IO;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Workspace;
using AppBrief.Pipeline.Engine;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class D04D05AppFlowTests
{
    [Test]
    public async Task NormalAppRun_WritesBothD04AndD05_DocxMdPdf_AndKeepsFilesOnDisk()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-D04D05-AppFlow-" + Guid.NewGuid().ToString("N"));
        var sourceDir = Path.Combine(root, "src");
        var wsDir = Path.Combine(root, "ws");
        Directory.CreateDirectory(sourceDir);
        Directory.CreateDirectory(wsDir);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(sourceDir, "Sample.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>");
            await File.WriteAllTextAsync(Path.Combine(sourceDir, "OrderService.cs"),
                "namespace Sample; public class OrderService { public bool Validate(int x) { if (x <= 0) return false; return true; } }");

            var ws = new WorkspaceService();
            var layout = ws.CreateWorkspace(wsDir, "SampleApp", null, new[] { sourceDir });
            using var host = new PipelineRunHost(workspace: ws, diagramArtifacts: new DiagramArtifactService());
            var request = new RunRequest(
                wsDir,
                "SampleApp",
                sourceDir,
                null,
                null,
                SelectedDocumentIds: new HashSet<int> { 11, 12 });
            var plan = host.CreatePlan(request);
            var pause = new PipelinePauseTokenSource();
            var result = await host.ExecuteAsync(plan, new NoopReporter(), pause, CancellationToken.None);
            Assert.That(result, Is.Not.Null);

            var revDir = Path.Combine(layout.OutputsDirectory, "1.0");
            var files = Directory.GetFiles(revDir);

            Assert.That(files.Any(f => f.Contains("High-Level_Design", StringComparison.OrdinalIgnoreCase) && f.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)), Is.True, "D04 DOCX missing");
            Assert.That(files.Any(f => f.Contains("High-Level_Design", StringComparison.OrdinalIgnoreCase) && f.EndsWith(".md", StringComparison.OrdinalIgnoreCase)), Is.True, "D04 MD missing");
            Assert.That(files.Any(f => f.Contains("High-Level_Design", StringComparison.OrdinalIgnoreCase) && f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)), Is.True, "D04 PDF missing");

            Assert.That(files.Any(f => f.Contains("Low-Level_Design", StringComparison.OrdinalIgnoreCase) && f.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)), Is.True, "D05 DOCX missing");
            Assert.That(files.Any(f => f.Contains("Low-Level_Design", StringComparison.OrdinalIgnoreCase) && f.EndsWith(".md", StringComparison.OrdinalIgnoreCase)), Is.True, "D05 MD missing");
            Assert.That(files.Any(f => f.Contains("Low-Level_Design", StringComparison.OrdinalIgnoreCase) && f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)), Is.True, "D05 PDF missing");
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    private sealed class NoopReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) => _ = snapshot;
    }
}
