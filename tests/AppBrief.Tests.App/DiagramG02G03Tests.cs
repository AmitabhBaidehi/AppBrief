using System.IO;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Workspace;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class DiagramG02G03Tests
{
    [Test]
    public async Task PipelineRunHost_WithDiagramService_WritesStandaloneG02AndG03SvgAndPng()
    {
        var root = FindRepositoryRoot();
        var source = Path.Combine(root, "tests", "fixtures", "golden-webforms");
        var tempDir = Path.Combine(Path.GetTempPath(), "appbrief-g02g03-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var ws = new WorkspaceService();
            var layout = ws.CreateWorkspace(tempDir, "GoldenDiagrams", null, new[] { source });

            using var host = new PipelineRunHost(workspace: ws, diagramArtifacts: new DiagramArtifactService());
            using var vm = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System);

            var req = new RunRequest(tempDir, "GoldenDiagrams", source, null, null);
            await vm.StartAsync(req);

            Assert.That(vm.Stages.Select(s => s.Name), Does.Contain("diagrams.write"));
            var outDir = Path.Combine(layout.OutputsDirectory, "1.0");
            Assert.That(File.Exists(Path.Combine(outDir, "G02-System_Context.svg")), Is.True);
            Assert.That(File.Exists(Path.Combine(outDir, "G02-System_Context.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(outDir, "G03-Component_Dependency.svg")), Is.True);
            Assert.That(File.Exists(Path.Combine(outDir, "G03-Component_Dependency.png")), Is.True);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch (IOException) { }
        }
    }

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Directory.Build.props"))) return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Repository root not found.");
    }
}
