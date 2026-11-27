using System.IO;
using System.Linq;
using AppBrief.App.ViewModels;
using AppBrief.App.Services;
using AppBrief.Contracts.Documents;
using AppBrief.Documents.Catalog;
using AppBrief.Documents.Model;
using AppBrief.Documents.Preview;
using NUnit.Framework;

namespace AppBrief.Tests.App;

/// <summary>
/// Documents screen: pack tree, Preview / Sources / Revision tabs, quality counts and the New marker
/// (FR-UI-02, FR-UI-03, FR-FACT-05).
/// </summary>
[TestFixture]
public sealed class DocumentsScreenTests
{
    private static readonly string[] DeliverableIds = Enumerable.Range(1, 10).Select(number => $"D{number:00}")
        .Concat(new[] { "G01", "G02", "G03" }).ToArray();
    private static readonly int[] LegacyDocumentIds = { 1, 2, 3, 4, 5, 10, 11, 12, 15, 16 };
    private string _root = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "AppBrief_DocsScreen_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    [TearDown]
    public void TearDown()
    {
        if (!Directory.Exists(_root))
        {
            return;
        }

        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // A locked temporary file never fails the test result.
        }
    }

    [Test]
    public void Tree_GroupsDocumentsByPack_InPackOrder()
    {
        using var harness = new TestHarness();
        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(SampleDocument()));
        var groupedCount = screen.DeliverablePlanRows.GroupBy(row => row.Status).Sum(group => group.Count());

        Assert.That(screen.Tree.Select(group => group.Title), Is.EqualTo(DeliverableCatalog.Packs.Select(pack => pack.Name)));

        for (var index = 0; index < DeliverableCatalog.Packs.Count; index++)
        {
            Assert.That(
                screen.Tree[index].Rows.Select(row => row.Number),
                Is.EqualTo(DeliverableCatalog.Packs[index].DocumentIds));
        }

        var first = screen.Tree[0].Rows[0];
        Assert.That(first.Label, Is.EqualTo($"{first.Number} - {first.Title}"));
        Assert.That(screen.Documents.Select(row => row.Number), Is.EqualTo(Enumerable.Range(1, 16)));
    }

    [Test]
    public void ReadyAndPlanned_ComeFromTheRegistry()
    {
        using var harness = new TestHarness();
        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(SampleDocument()));

        foreach (var row in screen.Documents)
        {
            Assert.That(row.IsReady, Is.EqualTo(DocumentGeneratorRegistry.IsRegistered(row.Number)));
            Assert.That(row.StatusText, Is.EqualTo(row.IsReady ? "Not produced yet" : "Planned"));
        }
    }

    [Test]
    public void DeliverablePlan_ShowsThirteenRowsWithReconciledFreshStatusCounts()
    {
        using var harness = new TestHarness();
        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(SampleDocument()));
        var groupedCount = screen.DeliverablePlanRows.GroupBy(row => row.Status).Sum(group => group.Count());

        Assert.Multiple(() =>
        {
            Assert.That(screen.DeliverablePlanRows.Select(row => row.DeliverableId), Is.EqualTo(DeliverableIds));
            Assert.That(screen.DeliverablePlanRows.Count, Is.EqualTo(13));
            Assert.That(screen.DeliverablePlanRows.Count(row => row.Status == "Planned"), Is.EqualTo(13));
            Assert.That(screen.DeliverablePlanRows.Count(row => row.Status == "NotSupportedYet"), Is.Zero);
            Assert.That(screen.DeliverablePlanRows.Count(row => row.Status == "Generated"), Is.Zero);
            Assert.That(groupedCount, Is.EqualTo(screen.DeliverablePlanRows.Count));
            Assert.That(screen.DeliverablePlanSummary, Does.Contain("Planned: 13"));
            Assert.That(screen.DeliverablePlanSummary, Does.Not.Contain("NotSupportedYet"));
        });
    }

    [Test]
    public void ProjectOverviewResult_DescribesLiveCachedAndNoAiOutcomes()
    {
        Assert.Multiple(() =>
        {
            Assert.That(DocumentsViewModel.FormatProjectOverviewResult(true, false, null), Is.EqualTo("Generated (AI, Live)"));
            Assert.That(DocumentsViewModel.FormatProjectOverviewResult(true, true, null), Is.EqualTo("Generated (AI, Cached)"));
            Assert.That(DocumentsViewModel.FormatProjectOverviewResult(false, false, "local provider unavailable"), Is.EqualTo("Generated (no AI - local provider unavailable)"));
            Assert.That(DocumentsViewModel.FormatProjectOverviewResult(false, false, "Replay cache miss"), Does.Contain("No AI was called"));
            Assert.That(DocumentsViewModel.FormatProjectOverviewResult(false, false, "Replay cache miss"), Does.Contain("Turn off 'Use saved results only' in Settings to call the AI provider"));
        });
    }

    [Test]
    public async Task NewMarker_ClearsAfterTheDocumentIsOpened()
    {
        using var harness = new TestHarness();
        var project = CreateProjectWithDocumentOne(harness.Root);
        harness.ViewModel.WorkspaceFolder = project;

        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(SampleDocument()));
        var row = screen.Documents.Single(item => item.Number == 1);

        Assert.That(row.Exists, Is.True);
        Assert.That(row.IsNew, Is.True, "A document written in this session is marked New");
        Assert.That(screen.ShowEmptyState, Is.False);

        await screen.OpenAsync(row).ConfigureAwait(false);

        Assert.That(row.IsNew, Is.False);
        Assert.That(screen.SelectedDocument, Is.SameAs(row));
    }

    [Test]
    public async Task Preview_ShowsCoverHeadingsTablesAndConfidence_WithMethodAndLimitationsLast()
    {
        using var harness = new TestHarness();
        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(SampleDocument()));

        await screen.OpenAsync(screen.Documents.Single(row => row.Number == 1)).ConfigureAwait(false);

        Assert.That(screen.PreviewBlocks[0].Kind, Is.EqualTo("cover"));
        Assert.That(screen.PreviewBlocks.Any(block => block.Kind == "heading"), Is.True);
        Assert.That(screen.PreviewBlocks.Any(block => block.Kind == "table"), Is.True);
        Assert.That(screen.PreviewBlocks.Any(block => block.Confidence == "Confirmed"), Is.True);
        Assert.That(screen.PreviewBlocks.Any(block => block.Confidence == "Needs review"), Is.True);

        var lastHeading = screen.PreviewBlocks.Last(block => block.Kind == "heading");
        Assert.That(lastHeading.Text, Is.EqualTo("8. Method and limitations"));

        Assert.That(screen.ConfirmedCount, Is.GreaterThan(0));
        Assert.That(screen.NeedsReviewCount, Is.GreaterThan(0));
        Assert.That(screen.CouldNotDetermine, Is.Not.Empty);
    }

    [Test]
    public async Task Sources_ListTheFactIdsOfEachSection_AndRevisionTab_ShowsTheRevisionTable()
    {
        using var harness = new TestHarness();
        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(SampleDocument()));

        await screen.OpenAsync(screen.Documents.Single(row => row.Number == 1)).ConfigureAwait(false);

        Assert.That(screen.Sources.Select(source => source.FactId), Is.EqualTo(new List<string> { "fact:project:1", "fact:project:2", "fact:revision:1" }));
        Assert.That(screen.Sources.Select(source => source.Section).Distinct().Count(), Is.EqualTo(2));
        Assert.That(screen.RevisionBlocks, Is.Not.Empty);
        Assert.That(screen.RevisionBlocks[0].Kind, Is.EqualTo("table"));
    }

    [Test]
    public void ReopeningTheProject_ShowsTheDocumentsAlreadyWritten()
    {
        using var harness = new TestHarness();
        var project = CreateProjectWithDocumentOne(harness.Root);

        harness.ViewModel.WorkspaceFolder = project;
        var first = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(SampleDocument()));
        Assert.That(first.Documents.Single(row => row.Number == 1).Exists, Is.True);

        harness.ViewModel.WorkspaceFolder = project;
        var reopened = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(SampleDocument()));
        Assert.That(reopened.Documents.Single(row => row.Number == 1).Exists, Is.True,
            "The viewer reads the outputs folder, so a reopened project still lists its documents");
    }

    [Test]
    public async Task CopiedProject_IndexesAllWrittenDocumentsAndDeliverableClickOpensSameCatalogEntry()
    {
        using var harness = new TestHarness();
        var project = Path.Combine(_root, "NewTest-copy");
        var revision = Path.Combine(project, "outputs", "1.0");
        Directory.CreateDirectory(revision);
        foreach (var mapping in RecoveryDeliverableMapping.Documents.Where(item => item.LegacyGeneratorId.HasValue))
        {
            var legacyId = $"DOC-{mapping.LegacyGeneratorId!.Value:00}";
            await File.WriteAllTextAsync(Path.Combine(revision, $"NewTest-{mapping.LegacyName.Replace(' ', '_')}.md"), $"# {mapping.LegacyName}\nDocument ID: {legacyId}").ConfigureAwait(false);
        }

        var oldAbsoluteEntries = LegacyDocumentIds.Where(number => number is 10 or 11 or 12 or 16).Select(number =>
            new DocumentOutputIndexEntry(number, "legacy", new[] { Path.Combine(_root, "original", "legacy.docx") }, DateTimeOffset.UtcNow));
        await File.WriteAllTextAsync(Path.Combine(revision, DocumentOutputIndex.FileName), System.Text.Json.JsonSerializer.Serialize(oldAbsoluteEntries)).ConfigureAwait(false);
        harness.ViewModel.WorkspaceFolder = project;
        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(null));

        Assert.Multiple(() =>
        {
            Assert.That(screen.DeliverablePlanRows.Count(row => row.Status == "Generated"), Is.EqualTo(11));
            Assert.That(screen.DeliverablePlanRows.Any(row => row.Status == "Planned"), Is.False);
            Assert.That(screen.Documents.Where(row => LegacyDocumentIds.Contains(row.Number))
                .All(row => row.Exists && row.FilePath is not null && row.FilePath.StartsWith(revision, StringComparison.OrdinalIgnoreCase)), Is.True);
        });

        await screen.OpenDeliverableCommand.ExecuteAsync(screen.DeliverablePlanRows.Single(row => row.DeliverableId == "D07")).ConfigureAwait(false);
        Assert.That(screen.SelectedDocument?.Number, Is.EqualTo(3));
        Assert.That(screen.HasPreview, Is.True);
        Assert.That(string.Join(" ", screen.PreviewBlocks.Select(block => block.Text)), Does.Contain("D07"));
        Assert.That(string.Join(" ", screen.PreviewBlocks.Select(block => block.Text)), Does.Not.Contain("DOC-03"));
        Assert.That(screen.OpenFileCommand.CanExecute(null), Is.True);
        Assert.That(screen.OpenFolderCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void NoDocumentYet_ShowsTheEmptyState()
    {
        using var harness = new TestHarness();
        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(null));

        Assert.That(screen.ShowEmptyState, Is.True);
        Assert.That(screen.EmptyStateText, Is.EqualTo("No documents yet. Run the analysis to produce them."));
        Assert.That(screen.OpenFileCommand.CanExecute(null), Is.False);
        Assert.That(screen.OpenFolderCommand.CanExecute(null), Is.False);
    }

    [Test]
    public async Task ExportPdf_ExportsTheOpenDocumentAndReportsTheDestination()
    {
        using var harness = new TestHarness();
        harness.ViewModel.WorkspaceFolder = CreateProjectWithDocumentOne(harness.Root);
        harness.ViewModel.ProjectName = "Contoso";
        var exporter = new FakeDocumentExportService();
        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(SampleDocument()), exporter);
        await screen.OpenAsync(screen.Documents.Single(row => row.Number == 1)).ConfigureAwait(false);

        await screen.ExportPdfCommand.ExecuteAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(exporter.ExportedFormat, Is.EqualTo(ExportFormat.Pdf));
        Assert.That(exporter.ExportedDocument?.Metadata.Title, Is.EqualTo("Inventory and Technology Stack"));
        Assert.That(screen.ExportStatus, Is.EqualTo("Exported to sample.pdf."));
    }

    [Test]
    public async Task ExportSelectedPack_UsesOnlyGeneratedFilesForThatPack()
    {
        using var harness = new TestHarness();
        harness.ViewModel.WorkspaceFolder = CreateProjectWithDocumentOne(harness.Root);
        harness.ViewModel.ProjectName = "Contoso";
        var exporter = new FakeDocumentExportService();
        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(SampleDocument()), exporter);
        await screen.OpenAsync(screen.Documents.Single(row => row.Number == 1)).ConfigureAwait(false);

        await screen.ExportSelectedPackCommand.ExecuteAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(exporter.ExportedPaths, Has.Count.EqualTo(2));
        Assert.That(exporter.ExportedPaths!.All(File.Exists), Is.True);
        Assert.That(screen.ExportStatus, Is.EqualTo("ZIP pack exported to sample.zip."));
    }

    private string CreateProjectWithDocumentOne(string root)
    {
        var project = Path.Combine(root, "project");
        var revision = Path.Combine(project, "outputs", "1.0");
        Directory.CreateDirectory(revision);
        var docx = Path.Combine(revision, "Contoso-Inventory.docx");
        var markdown = Path.Combine(revision, "Contoso-Inventory.md");
        File.WriteAllText(docx, "docx");
        File.WriteAllText(markdown, "markdown");

        var entries = new List<DocumentOutputIndexEntry>
        {
            new(1, "Inventory and Technology Stack", new[] { docx, markdown }, new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero))
        };

        File.WriteAllText(
            Path.Combine(revision, DocumentOutputIndex.FileName),
            System.Text.Json.JsonSerializer.Serialize(entries));

        return project;
    }

    private static DocumentModel SampleDocument() => new(
        new DocumentMetadata("Inventory and Technology Stack", "Contoso", "1", "1.0", new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero)),
        new[]
        {
            new DocumentSection(
                "1. Projects",
                new DocumentElement[]
                {
                    new ParagraphElement("The solution holds one project.", DocumentElementConfidence.Confirmed),
                    new TableElement(
                        new List<string> { "Project", "Target" },
                        new[] { new TableRow(new List<TableCell> { new TableCell("Contoso.Web"), new TableCell("net472") }) },
                        "Projects",
                        DocumentElementConfidence.Inferred)
                },
                new List<string> { "fact:project:1", "fact:project:2" }),
            new DocumentSection(
                "2. Revision table",
                new DocumentElement[]
                {
                    new TableElement(
                        new List<string> { "Revision", "Date", "Author" },
                        new List<TableRow> { new(new List<TableCell> { new TableCell("1.0"), new TableCell("2026-11-24"), new TableCell("Engine") }) },
                        "Revisions",
                        DocumentElementConfidence.Confirmed)
                },
                new List<string> { "fact:revision:1" }),
            new DocumentSection(
                "8. Method and limitations",
                new DocumentElement[]
                {
                    new ParagraphElement("The database was not supplied, so no table facts are included.", DocumentElementConfidence.Skipped)
                },
                Array.Empty<string>())
        });

    private sealed class FakePreviewSource : IDocumentPreviewSource
    {
        private readonly DocumentModel? _document;

        public FakePreviewSource(DocumentModel? document) => _document = document;

        public Task<DocumentModel?> LoadAsync(int documentNumber, string? workspaceFolder, CancellationToken cancellationToken)
        {
            _ = documentNumber;
            _ = workspaceFolder;
            _ = cancellationToken;
            return Task.FromResult(_document);
        }
    }

    private sealed class FakeDocumentExportService : IDocumentExportService
    {
        public DocumentModel? ExportedDocument { get; private set; }
        public ExportFormat? ExportedFormat { get; private set; }
        public IReadOnlyList<string>? ExportedPaths { get; private set; }

        public Task<string?> ExportDocumentAsync(DocumentModel document, ExportFormat format, string defaultFileName, CancellationToken cancellationToken)
        {
            ExportedDocument = document;
            ExportedFormat = format;
            _ = defaultFileName;
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<string?>("sample.pdf");
        }

        public Task<string?> ExportPackAsync(IReadOnlyList<string> filePaths, string projectName, CancellationToken cancellationToken)
        {
            ExportedPaths = filePaths;
            _ = projectName;
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<string?>("sample.zip");
        }
    }
}
