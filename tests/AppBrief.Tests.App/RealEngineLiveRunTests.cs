using System.IO;
using AppBrief.App.Run;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Pipeline;
using AppBrief.App.Services;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Workspace;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class RealEngineLiveRunTests
{
    private static readonly string[] ExpectedStageNames = { "extractors.code.inventory", "extractors.code.csharp", "documents.write" };

    [Test]
    public void RealEngine_GoldenWebForms_EndsWithDoneStagesAndRealCounters()
    {
        var root = FindRepositoryRoot();
        var source = Path.Combine(root, "tests", "fixtures", "golden-webforms");
        var workspaceRoot = Path.Combine(Path.GetTempPath(), "appbrief-real-run-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspaceRoot);

        var workspaceService = new WorkspaceService();
        _ = workspaceService.CreateWorkspace(workspaceRoot, "GoldenShop", null, new[] { source });

        using var host = new PipelineHostWrapper(workspaceService);
        using var vm = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System);

        var request = new RunRequest(workspaceRoot, "GoldenShop", source, null, null);
        vm.StartAsync(request).GetAwaiter().GetResult();

        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.CompletedWithWarnings), "Files=" + vm.Files + " Entities=" + vm.Entities + " Warnings=" + vm.Warnings + " || " + vm.CompletionMessage + " || " + string.Join(" | ", vm.Stages.Select(s => s.Name + "=" + s.StatusLabel + ":" + s.Detail)) + " || " + vm.BuildLogText());
        Assert.That(
            vm.Stages.Select(stage => stage.Name).ToList(),
            Is.EqualTo(ExpectedStageNames),
            "Stages must run in plan order and end with the document stage");
        Assert.That(vm.Stages.All(stage => stage.Status == StepStatus.Done), Is.True, string.Join(", ", vm.Stages.Select(stage => stage.Name + "=" + stage.StatusLabel)));
        Assert.That(vm.ProgressText, Is.EqualTo("100%"));
        // The engine reports work units per stage/project (1 inventory unit + N project units + 1 document stage unit):
        // file-level counters need stage telemetry that does not exist yet (FR-PRG-03 partial).
        var expectedEntities = Directory.GetFiles(source, "*.csproj", SearchOption.AllDirectories).Length + 2;
        Assert.That(vm.Entities, Is.EqualTo(expectedEntities), "Entities=" + vm.Entities);
        Assert.That(vm.FilesText, Is.EqualTo("—"));
        Assert.That(vm.CompletionMessage, Does.Contain("items that need review"));

        try
        {
            Directory.Delete(workspaceRoot, recursive: true);
        }
        catch (IOException)
        {
            // Temporary workspace; best effort cleanup.
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Directory.Build.props")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root was not found.");
    }

    private sealed class PipelineHostWrapper : IRunHost, IDisposable
    {
        private readonly PipelineRunHost _inner;

        public PipelineHostWrapper(IWorkspaceService workspace)
        {
            _inner = new PipelineRunHost(workspace);
        }

        public bool CanResume => _inner.CanResume;

        public RunPlan CreatePlan(RunRequest request) => _inner.CreatePlan(request);

        public Task<RunExecutionResult> ExecuteAsync(RunPlan plan, IRunProgressReporter reporter, PipelinePauseTokenSource pauseToken, CancellationToken cancellationToken)
            => _inner.ExecuteAsync(plan, reporter, pauseToken, cancellationToken);

        public Task<RunExecutionResult> ResumeAsync(IRunProgressReporter reporter, PipelinePauseTokenSource pauseToken, CancellationToken cancellationToken)
            => _inner.ResumeAsync(reporter, pauseToken, cancellationToken);

        public Task<AppBrief.Contracts.Coverage.CoverageSummary> ReadCoverageAsync(CancellationToken cancellationToken)
            => _inner.ReadCoverageAsync(cancellationToken);

        public string LogsDirectory(string workspaceRoot) => _inner.LogsDirectory(workspaceRoot);

        public void Dispose() => _inner.Dispose();
    }
}
