using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Pipeline;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Providers;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Stages;
using NUnit.Framework;

namespace AppBrief.Tests.App;

/// <summary>
/// The product owner asked for HLD (DOC-11) and LLD (DOC-12) only: these tests lock the default selection,
/// the skipped standalone diagram stage and the time the two documents take on a large synthetic project.
/// </summary>
[TestFixture]
public sealed class HldLldOnlyScopeTests
{
    private const string DiagramStageName = "diagrams.write";
    private static readonly int[] ExpectedDocumentIds = { 11, 12 };

    [Test]
    public void DocumentsScreen_SelectsHldAndLldOnly()
    {
        using var harness = CreateHarness(out _);
        var documents = new DocumentsViewModel(harness.ViewModel);

        Assert.That(documents.SelectedDocumentIds.OrderBy(id => id), Is.EqualTo(ExpectedDocumentIds));
        Assert.That(documents.IsDocumentSelected(10), Is.False, "SRS is not produced by default");
        Assert.That(documents.IsDocumentSelected(16), Is.False, "Project overview is not produced by default");
        Assert.That(documents.Documents.Single(row => row.Number == 11).IsSelected, Is.True);
        Assert.That(documents.Documents.Single(row => row.Number == 12).IsSelected, Is.True);
        Assert.That(documents.Documents.Where(row => row.IsSelected).Select(row => row.Number).OrderBy(id => id),
            Is.EqualTo(ExpectedDocumentIds));
    }

    [Test]
    public void GenerateAiDocuments_RequestsHldAndLldOnly()
    {
        using var harness = CreateHarness(out _);
        var documents = new DocumentsViewModel(harness.ViewModel);
        RunRequest? requested = null;
        documents.ProjectOverviewRequested += (_, args) => requested = args.Request;

        documents.GenerateAiDocuments();

        Assert.That(requested, Is.Not.Null);
        Assert.That(requested!.SelectedDocumentIds, Is.Not.Null);
        Assert.That(requested.SelectedDocumentIds!.OrderBy(id => id), Is.EqualTo(ExpectedDocumentIds));
        Assert.That(requested.SkipExtractionIfFactsExist, Is.True);
    }

    [Test]
    public void Plan_HldAndLldOnly_SkipsStandaloneDiagramStage()
    {
        var repositoryRoot = FindRepositoryRoot();
        var source = Path.Combine(repositoryRoot, "tests", "fixtures", "golden-webforms");
        var workspaceRoot = Path.Combine(Path.GetTempPath(), "appbrief-scope-plan-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspaceRoot);

        try
        {
            var workspace = new WorkspaceService();
            _ = workspace.CreateWorkspace(workspaceRoot, "GoldenShop", null, new[] { source });
            using var host = new PipelineRunHost(workspace, diagramArtifacts: new DiagramArtifactService());

            var hldLldPlan = host.CreatePlan(new RunRequest(workspaceRoot, "GoldenShop", source, null, null,
                new HashSet<int> { 11, 12 }));
            var fullPlan = host.CreatePlan(new RunRequest(workspaceRoot, "GoldenShop", source, null, null));

            Assert.That(hldLldPlan.Steps.Select(step => step.StageId.Value), Has.No.Member(DiagramStageName));
            Assert.That(hldLldPlan.Steps.Select(step => step.StageId.Value), Has.Member(DocumentWritingStage.StageName));
            Assert.That(fullPlan.Steps.Select(step => step.StageId.Value), Has.Member(DiagramStageName),
                "A run that asks for more than HLD/LLD still writes the standalone diagram set");
        }
        finally
        {
            TryDelete(workspaceRoot);
        }
    }

    [Test]
    [Category("Slow")]
    public async Task HldAndLldOnly_OnLargeProject_CompleteWithinTenMinutes()
    {
        var root = Path.Combine(Path.GetTempPath(), "appbrief-hldlld-bench-" + Guid.NewGuid().ToString("N"));
        var sourceRoot = Path.Combine(root, "src");
        var workspaceRoot = Path.Combine(root, "workspace");
        Directory.CreateDirectory(sourceRoot);
        Directory.CreateDirectory(workspaceRoot);

        try
        {
            var lines = await CreateLargeProjectAsync(sourceRoot).ConfigureAwait(false);
            var workspace = new WorkspaceService();
            workspace.CreateWorkspace(workspaceRoot, "LargeBench", inputPaths: new[] { sourceRoot });
            workspace.SaveProjectFile(workspaceRoot, workspace.ReadProjectFile(workspaceRoot) with
            {
                ProviderProfileId = "gemini",
                ProviderModelTag = "mock-dynamic"
            });

            var provider = new InstantEvidenceProvider();
            using var host = new PipelineRunHost(workspace, diagramArtifacts: new DiagramArtifactService(), providerRuntimeFactory: (profile, policy) => new ProviderRuntime(
                provider,
                new ProviderStatus(policy?.Mode ?? ProcessingMode.LocalOnly, policy?.Classification ?? DataClassification.Confidential, profile.Id, "mock-dynamic", profile.MaxInputTokens)));
            using var live = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System);
            host.AttachArtifactSink(live);

            var startedAt = DateTimeOffset.UtcNow;
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            await live.StartAsync(new RunRequest(workspaceRoot, "LargeBench", sourceRoot, null, null,
                new HashSet<int> { 11, 12 })).ConfigureAwait(false);
            elapsed.Stop();

            var outcome = host.LastDocumentOutcome;
            Assert.That(outcome, Is.Not.Null);
            Assert.That(outcome!.Produced.Select(item => item.DocumentNumber).OrderBy(id => id), Is.EqualTo(ExpectedDocumentIds),
                "Only HLD and LLD are produced for a HLD/LLD-only request");
            Assert.That(outcome.Failed, Is.Empty, string.Join("; ", outcome.Failed.Select(item => item.DocumentNumber + ": " + item.Cause)));
            Assert.That(live.RunState, Is.EqualTo(AppRunState.Success).Or.EqualTo(AppRunState.Warning));
            Assert.That(provider.Calls, Is.EqualTo(4), "Two narrative HLD sections and two narrative LLD sections");

            await TestContext.Out.WriteLineAsync(FormattableString.Invariant(
                $"HLD/LLD-only benchmark: {lines:N0} generated C# lines, docs 11+12 in {elapsed.Elapsed.TotalSeconds:F1}s (started {startedAt:O}), provider calls {provider.Calls}."))
                .ConfigureAwait(false);

            Assert.That(elapsed.Elapsed, Is.LessThan(TimeSpan.FromMinutes(10)),
                "HLD and LLD must finish within 10 minutes even for a large project");
        }
        finally
        {
            TryDelete(root);
        }
    }

    private static async Task<long> CreateLargeProjectAsync(string sourceRoot)
    {
        const int projectCount = 10;
        const int filesPerProject = 250;
        long totalLines = 0;
        var solution = new StringBuilder();
        solution.AppendLine("Microsoft Visual Studio Solution File, Format Version 12.00");

        for (var projectIndex = 1; projectIndex <= projectCount; projectIndex++)
        {
            var projectName = FormattableString.Invariant($"Module{projectIndex:00}");
            var projectDirectory = Path.Combine(sourceRoot, projectName);
            Directory.CreateDirectory(projectDirectory);
            solution.AppendLine(FormattableString.Invariant(
                $"Project(\"{{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}}\") = \"{projectName}\", \"{projectName}\\{projectName}.csproj\", \"{{{Guid.NewGuid():B}}}\""));
            solution.AppendLine("EndProject");
            await File.WriteAllTextAsync(
                Path.Combine(projectDirectory, projectName + ".csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>")
                .ConfigureAwait(false);

            for (var fileIndex = 1; fileIndex <= filesPerProject; fileIndex++)
            {
                var file = new StringBuilder();
                file.AppendLine(FormattableString.Invariant($"namespace {projectName};"));
                file.AppendLine(FormattableString.Invariant($"public sealed class Service{fileIndex:000}"));
                file.AppendLine("{");
                for (var member = 1; member <= 39; member++)
                {
                    file.AppendLine(FormattableString.Invariant($"    public int Compute{member:00}(int x)"));
                    file.AppendLine("    {");
                    file.AppendLine(FormattableString.Invariant($"        if (x > {member}) return x + {member};"));
                    file.AppendLine("        return x * 2;");
                    file.AppendLine("    }");
                }

                file.AppendLine("}");
                var lineCount = 4 + (39 * 5);
                while (lineCount < 200)
                {
                    file.AppendLine("// Benchmark padding line");
                    lineCount++;
                }

                totalLines += lineCount;
                await File.WriteAllTextAsync(
                    Path.Combine(projectDirectory, FormattableString.Invariant($"Service{fileIndex:000}.cs")),
                    file.ToString()).ConfigureAwait(false);
            }
        }

        await File.WriteAllTextAsync(Path.Combine(sourceRoot, "LargeBench.sln"), solution.ToString()).ConfigureAwait(false);
        return totalLines;
    }

    private static TestHarness CreateHarness(out string workspaceFolder)
    {
        var harness = new TestHarness();
        var repositoryRoot = FindRepositoryRoot();
        workspaceFolder = harness.CreateFolder("workspace");
        harness.ViewModel.WorkspaceFolder = workspaceFolder;
        harness.ViewModel.ProjectName = "GoldenShop";
        harness.ViewModel.SourceRoot = Path.Combine(repositoryRoot, "tests", "fixtures", "golden-webforms");
        return harness;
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

        throw new DirectoryNotFoundException("Repository root not found from the test directory.");
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
            // Temporary benchmark data; best effort cleanup.
        }
    }

    private sealed class InstantEvidenceProvider : ITextGenerationProvider
    {
        private int _calls;

        public int Calls => Volatile.Read(ref _calls);

        public ProviderCapabilities GetCapabilities() => new(false, true, true, 8000, 1400, "mock", "mock-dynamic");

        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Interlocked.Increment(ref _calls);
            var marker = "Bundle: ";
            var bundleStart = request.Prompt.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
            using var parsed = System.Text.Json.JsonDocument.Parse(request.Prompt[bundleStart..]);
            var bundleId = parsed.RootElement.GetProperty("bundleId").GetString()!;
            var factIds = parsed.RootElement.GetProperty("allowedFactIds").EnumerateArray()
                .Select(item => item.GetString()!)
                .Take(1)
                .ToArray();
            var output = new AISectionOutput(
                bundleId,
                request.SectionId,
                request.SectionId,
                new System.Collections.Generic.List<AISectionStatement>
                {
                    new("ST-1", "The analysed source contains supporting evidence.", factIds.Length == 0 ? "Unknown" : "EvidenceBased",
                        factIds, Array.Empty<string>(), 0.9, false)
                },
                Array.Empty<string>(),
                Array.Empty<string>());
            return Task.FromResult(new GenerationResult(true, ContractJsonSerializer.Serialize(output), null, null, 80, 20, TimeSpan.Zero, "mock", "mock-dynamic"));
        }
    }
}
