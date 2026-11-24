using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Pipeline;
using AppBrief.Documents.Catalog;
using AppBrief.Documents.Stages;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

/// <summary>
/// Document stage: each supported document is written and published while the run continues, failures are
/// isolated, missing inputs are skipped with a reason, cancellation keeps finished documents and a re-run of
/// unchanged inputs is byte-identical (FR-PRG-05, FR-GEN-07, NFR-REL-04).
/// </summary>
[TestFixture]
public sealed class DocumentWritingStageTests
{
    private static readonly int[] BothDocuments = { 1, 2 };
    private static readonly int[] FirstDocument = { 1 };
    private static readonly int[] SecondDocument = { 2 };

    private string _root = null!;
    private string _outputs = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "AppBrief_Docs_" + Guid.NewGuid().ToString("N"));
        _outputs = Path.Combine(_root, "outputs");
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
            Directory.Delete(_root, true);
        }
        catch (IOException)
        {
            // A locked temporary file never fails the test result.
        }
    }

    [Test]
    public async Task SupportedDocuments_AreWrittenAndPublishedInNumberOrder()
    {
        var published = new List<DocumentArtifact>();
        var sink = new RecordingSink(published);
        var slowStarted = new TaskCompletionSource();

        var slow = new FakeProducer(2, DocumentInputRequirement.Database, async (directory, _) =>
        {
            slowStarted.TrySetResult();
            await Task.Delay(60, _);
            return await WriteAsync(directory, "two.md", "database document");
        });

        var fast = new FakeProducer(1, DocumentInputRequirement.SourceCode, async (directory, _) =>
        {
            await slowStarted.Task;
            return await WriteAsync(directory, "one.md", "inventory document");
        });

        var stage = new DocumentWritingStage(
            new[] { slow, fast },
            new DocumentStageInputs(true, true, "Contoso", "Shop"),
            _outputs,
            sink);

        var status = await stage.ExecuteAsync(new NullReporter());

        Assert.That(status, Is.EqualTo(WorkStatus.Done));
        Assert.That(published.Select(item => item.DocumentNumber), Is.EqualTo(BothDocuments),
            "A document must be published as soon as it is written, not at the end");
        Assert.That(stage.LastOutcome!.Produced.Select(item => item.DocumentNumber), Is.EqualTo(BothDocuments));
        Assert.That(File.Exists(Path.Combine(_outputs, "one.md")), Is.True);
        Assert.That(File.Exists(Path.Combine(_outputs, "two.md")), Is.True);
        Assert.That(published.All(item => item.ReadyAtUtc.Offset == TimeSpan.Zero), Is.True);
    }

    [Test]
    public async Task OneFailingDocument_DoesNotStopTheOthers()
    {
        var published = new List<DocumentArtifact>();
        var failing = new FakeProducer(1, DocumentInputRequirement.SourceCode, (_, _) =>
            throw new InvalidOperationException("the facts are inconsistent"));
        var working = new FakeProducer(2, DocumentInputRequirement.Database, (directory, _) =>
            WriteAsync(directory, "two.md", "ok"));

        var stage = new DocumentWritingStage(
            new[] { failing, working },
            new DocumentStageInputs(true, true, "Contoso", "Shop"),
            _outputs,
            new RecordingSink(published));

        var status = await stage.ExecuteAsync(new NullReporter());

        Assert.That(status, Is.EqualTo(WorkStatus.Warning));
        Assert.That(published.Select(item => item.DocumentNumber), Is.EqualTo(SecondDocument));
        Assert.That(stage.LastOutcome!.Failed.Count, Is.EqualTo(1));
        Assert.That(stage.LastOutcome.Failed[0].DocumentNumber, Is.EqualTo(1));
        Assert.That(stage.LastOutcome.Failed[0].Cause, Does.Contain("facts are inconsistent"));
        Assert.That(stage.LastOutcome.Failed[0].Fix, Is.Not.Empty);
    }

    [Test]
    public async Task DocumentWithMissingInput_IsSkippedWithReason_AndNeverWritten()
    {
        var published = new List<DocumentArtifact>();
        var databaseDocument = new FakeProducer(2, DocumentInputRequirement.Database, (directory, _) =>
            WriteAsync(directory, "two.md", "should not run"));

        var stage = new DocumentWritingStage(
            new[] { databaseDocument },
            new DocumentStageInputs(true, false, "Contoso", null),
            _outputs,
            new RecordingSink(published));

        var status = await stage.ExecuteAsync(new NullReporter());

        Assert.That(status, Is.EqualTo(WorkStatus.Done));
        Assert.That(published, Is.Empty);
        Assert.That(stage.LastOutcome!.Skipped.Count, Is.EqualTo(1));
        Assert.That(stage.LastOutcome.Skipped[0].DocumentNumber, Is.EqualTo(2));
        Assert.That(stage.LastOutcome.Skipped[0].Reason, Does.Contain("Needs a database"));
        Assert.That(Directory.Exists(_outputs) ? Directory.GetFiles(_outputs) : Array.Empty<string>(), Is.Empty);
    }

    [Test]
    public async Task Cancel_KeepsDocumentsAlreadyWritten()
    {
        using var cancellation = new CancellationTokenSource();
        var published = new List<DocumentArtifact>();

        var first = new FakeProducer(1, DocumentInputRequirement.SourceCode, async (directory, _) =>
        {
            var paths = await WriteAsync(directory, "one.md", "kept");
            await cancellation.CancelAsync();
            return paths;
        });

        var second = new FakeProducer(2, DocumentInputRequirement.Database, async (directory, token) =>
        {
            await Task.Delay(80, token);
            return await WriteAsync(directory, "two.md", "not reached");
        });

        var stage = new DocumentWritingStage(
            new[] { first, second },
            new DocumentStageInputs(true, true, "Contoso", "Shop"),
            _outputs,
            new RecordingSink(published));

        var status = await stage.ExecuteAsync(new NullReporter(), cancellation.Token);

        Assert.That(status, Is.EqualTo(WorkStatus.Cancelled));
        Assert.That(File.Exists(Path.Combine(_outputs, "one.md")), Is.True);
        Assert.That(File.Exists(Path.Combine(_outputs, "two.md")), Is.False);
        Assert.That(published.Select(item => item.DocumentNumber), Is.EqualTo(FirstDocument));
    }

    [Test]
    public async Task ReRunOfUnchangedInputs_WritesByteIdenticalDocuments()
    {
        var producer = new FakeProducer(1, DocumentInputRequirement.SourceCode, (directory, _) =>
            WriteAsync(directory, "one.md", "stable body"));

        var stage = new DocumentWritingStage(
            new[] { producer },
            new DocumentStageInputs(true, false, "Contoso", null),
            _outputs);

        await stage.ExecuteAsync(new NullReporter());
        var firstBytes = await File.ReadAllBytesAsync(Path.Combine(_outputs, "one.md"));

        await stage.ExecuteAsync(new NullReporter());
        var secondBytes = await File.ReadAllBytesAsync(Path.Combine(_outputs, "one.md"));

        Assert.That(secondBytes, Is.EqualTo(firstBytes));
    }

    private static async Task<IReadOnlyList<string>> WriteAsync(string directory, string fileName, string body)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, fileName);
        await File.WriteAllTextAsync(path, body);
        return new[] { path };
    }

    private sealed class FakeProducer : IDocumentProducer
    {
        private readonly Func<string, CancellationToken, Task<IReadOnlyList<string>>> _write;

        public FakeProducer(int number, DocumentInputRequirement requirement, Func<string, CancellationToken, Task<IReadOnlyList<string>>> write)
        {
            DocumentNumber = number;
            Requirement = requirement;
            _write = write;
            Title = "Document " + number;
        }

        public int DocumentNumber { get; }

        public string Title { get; }

        public DocumentInputRequirement Requirement { get; }

        public ValueTask<IReadOnlyList<string>> ProduceAsync(string outputDirectory, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return new ValueTask<IReadOnlyList<string>>(_write(outputDirectory, cancellationToken));
        }
    }

    private sealed class NullReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) => _ = snapshot;
    }

    private sealed class RecordingSink : IDocumentArtifactSink
    {
        private readonly List<DocumentArtifact> _items;

        public RecordingSink(List<DocumentArtifact> items) => _items = items;

        public void Publish(DocumentArtifact artifact) => _items.Add(artifact);
    }
}
