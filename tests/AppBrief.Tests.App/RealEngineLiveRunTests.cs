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
    private static readonly string[] ExpectedStageNames =
    {
        "extractors.code.inventory",
        "extractors.code.csharp",
        "extractors.code.webforms",
        "extractors.code.webservices",
        "documents.write"
    };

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
        // The engine reports work units per stage/project (1 inventory unit + N project units per code stage + 1 document stage unit):
        // file-level counters need stage telemetry that does not exist yet (FR-PRG-03 partial).
        var projectCount = Directory.GetFiles(source, "*.csproj", SearchOption.AllDirectories).Length;
        var perProjectCodeStages = ExpectedStageNames.Length - 2;
        var expectedEntities = 1 + (projectCount * perProjectCodeStages) + 1;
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

    [Test]
    public async Task RealEngine_GoldenServices_ExtractsNonZeroServicesAndOperations()
    {
        var root = FindRepositoryRoot();
        var sourceFixture = Path.Combine(root, "tests", "fixtures", "golden-services");
        var tempRoot = Path.Combine(Path.GetTempPath(), "appbrief-services-run-" + Guid.NewGuid().ToString("N"));
        var disposableSource = Path.Combine(tempRoot, "source");
        var workspaceRoot = Path.Combine(tempRoot, "workspace");
        Directory.CreateDirectory(disposableSource);
        Directory.CreateDirectory(workspaceRoot);

        foreach (var dir in Directory.GetDirectories(sourceFixture, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(Path.Combine(disposableSource, Path.GetRelativePath(sourceFixture, dir)));
        }
        foreach (var file in Directory.GetFiles(sourceFixture, "*", SearchOption.AllDirectories))
        {
            File.Copy(file, Path.Combine(disposableSource, Path.GetRelativePath(sourceFixture, file)), overwrite: true);
        }

        var workspaceService = new WorkspaceService();
        _ = workspaceService.CreateWorkspace(workspaceRoot, "GoldenServices", null, new[] { disposableSource });

        using var host = new PipelineHostWrapper(workspaceService);
        using var vm = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System);

        var request = new RunRequest(workspaceRoot, "GoldenServices", disposableSource, null, null);
        await vm.StartAsync(request);

        Assert.That(vm.Stages.Select(s => s.Name).ToList(), Does.Contain("extractors.code.webservices"));
        Assert.That(vm.Stages.All(s => s.Status == StepStatus.Done), Is.True);

        var layout = workspaceService.OpenWorkspace(workspaceRoot);
        using var store = new AppBrief.FactStore.Storage.SqliteFactStore(layout.FactStorePath);
        await store.InitializeAsync();
        var opCount = 0;
        var configCount = 0;
        await foreach (var _ in store.QueryByTypeAsync(AppBrief.Contracts.Facts.EntityType.ServiceOperation)) opCount++;
        await foreach (var _ in store.QueryByTypeAsync(AppBrief.Contracts.Facts.EntityType.ConfigurationSetting)) configCount++;
        Assert.That(opCount, Is.GreaterThan(0), "Expected non-zero ServiceOperation facts");
        Assert.That(configCount, Is.GreaterThan(0), "Expected non-zero ConfigurationSetting facts");

        var d08Path = Directory.GetFiles(Path.Combine(layout.OutputsDirectory, "1.0"), "*Interfaces*.md").First();
        var d08 = await File.ReadAllTextAsync(d08Path);
        Assert.That(d08, Does.Contain("CalculatorService").Or.Contain("CustomerService"));

        try { Directory.Delete(tempRoot, recursive: true); } catch (IOException) { }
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
