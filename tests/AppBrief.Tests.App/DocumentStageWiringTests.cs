using System.IO;
using System.Linq;
using AppBrief.App.Run;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Pipeline;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Validation;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Planning;
using NUnit.Framework;

namespace AppBrief.Tests.App;

/// <summary>
/// The document stage is a real stage of the run: it sits last in the plan, publishes each document as soon as it
/// is ready, skips a document whose input is missing with a reason, and records entity mentions (FR-PRG-05,
/// FR-EXP-07, FR-FACT-05).
/// </summary>
[TestFixture]
public sealed class DocumentStageWiringTests
{
    private static readonly int[] ExpectedPublishedDocuments = { 1, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };


    [Test]
    public void Plan_PlacesTheDocumentStageLast_AndDependsOnEveryExtractionStage()
    {
        var root = FindRepositoryRoot();
        var source = Path.Combine(root, "tests", "fixtures", "golden-webforms");
        var workspaceRoot = Path.Combine(Path.GetTempPath(), "appbrief-plan-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspaceRoot);

        var workspaceService = new WorkspaceService();
        _ = workspaceService.CreateWorkspace(workspaceRoot, "GoldenShop", null, new[] { source });

        using var host = new PipelineRunHost(workspaceService);
        var plan = host.CreatePlan(new RunRequest(workspaceRoot, "GoldenShop", source, null, null));

        var last = plan.Steps[^1];
        Assert.That(last.Id.Value, Is.EqualTo(PipelineRunHost.DocumentsStepId));
        Assert.That(last.StageId.Value, Is.EqualTo(DocumentWritingStage.StageName));
        Assert.That(last.Layer, Is.EqualTo(PipelineLayer.L3Writing));
        Assert.That(
            last.DependsOn.Select(dependency => dependency.Value).OrderBy(value => value, StringComparer.Ordinal),
            Is.EqualTo(plan.Steps.Take(plan.Steps.Count - 1).Select(step => step.Id.Value).OrderBy(value => value, StringComparer.Ordinal)));
    }

    [Test]
    public async Task Run_WritesDocumentOne_PublishesIt_AndSkipsDocumentTwoWithAReason()
    {
        var root = FindRepositoryRoot();
        var source = Path.Combine(root, "tests", "fixtures", "golden-webforms");
        var workspaceRoot = Path.Combine(Path.GetTempPath(), "appbrief-docs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspaceRoot);

        var workspaceService = new WorkspaceService();
        var layout = workspaceService.CreateWorkspace(workspaceRoot, "GoldenShop", null, new[] { source });

        using var host = new PipelineRunHost(workspaceService);
        using var live = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System);
        host.AttachArtifactSink(live);

        await live.StartAsync(new RunRequest(workspaceRoot, "GoldenShop", source, null, null)).ConfigureAwait(false);

        Assert.That(live.ReadyDocuments.Select(document => document.DocumentNumber), Is.EquivalentTo(ExpectedPublishedDocuments),
            "One publish event per written document");

        var outputs = Path.Combine(layout.OutputsDirectory, DocumentWritingStage.RevisionFolder);
        var written = Directory.GetFiles(outputs);
        Assert.That(written.Any(path => path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)), Is.True);
        Assert.That(written.Any(path => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)), Is.True);

        foreach (var docxPath in written.Where(path => path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)))
        {
            await using var docxStream = File.OpenRead(docxPath);
            var validation = DocxValidator.Validate(docxStream);
            Assert.That(validation.SchemaErrorCount, Is.EqualTo(0), string.Join("; ", validation.SchemaErrors));
        }

        var outcome = host.LastDocumentOutcome;
        Assert.That(outcome, Is.Not.Null);
        var skipped = outcome!.Skipped.Single(skip => skip.DocumentNumber == 2);
        Assert.That(skipped.Reason, Does.Contain("database"));

        await using (var mentions = new SqliteEntityCoverageLedger(Path.Combine(layout.RootDirectory, "entity-coverage.db")))
        {
            var count = 0;
            await foreach (var _ in mentions.GetMentionsAsync().ConfigureAwait(false))
            {
                count++;
            }

            Assert.That(count, Is.GreaterThan(0), "A real run must record which section mentions which entity");
        }

        var firstMdPath = written.OrderBy(p => p, StringComparer.Ordinal).First(path => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase));
        var firstMarkdown = await File.ReadAllTextAsync(firstMdPath).ConfigureAwait(false);

        await live.StartAsync(new RunRequest(workspaceRoot, "GoldenShop", source, null, null)).ConfigureAwait(false);
        var secondMarkdown = await File.ReadAllTextAsync(firstMdPath).ConfigureAwait(false);

        Assert.That(secondMarkdown, Is.EqualTo(firstMarkdown), "Markdown output must be identical across two runs");

        await TestContext.Out.WriteLineAsync(
            $"documents written: {live.ReadyDocuments.Count}; files: {string.Join(", ", written.Select(Path.GetFileName))}; " +
            $"sizes: {string.Join(", ", written.Select(path => new FileInfo(path).Length))}");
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
}
