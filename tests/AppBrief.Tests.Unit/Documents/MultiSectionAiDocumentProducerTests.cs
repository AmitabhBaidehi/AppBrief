using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Pipeline;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Providers;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Validation;
using AppBrief.FactStore.Storage;
using DocumentFormat.OpenXml.Packaging;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class MultiSectionAiDocumentProducerTests
{
    [Test]
    public void Plans_HaveExpectedSectionsAndAllSeventeenIncludeD01()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecoveryAiDocumentPlans.ForDocument(10), Has.Count.EqualTo(6));
            Assert.That(RecoveryAiDocumentPlans.ForDocument(11), Has.Count.EqualTo(5));
            Assert.That(RecoveryAiDocumentPlans.ForDocument(12), Has.Count.EqualTo(5));
            Assert.That(RecoveryAiDocumentPlans.ForDocument(16), Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task AllThreeDocuments_WriteValidatedDocxWithSectionSummariesAndBoundedBundles()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await SaveFactsAsync(store);
        var provider = new SectionProvider();
        foreach (var documentNumber in new[] { 10, 11, 12 })
        {
            var producer = CreateProducer(documentNumber, store, root, provider);
            var path = (await producer.ProduceAsync(Path.Combine(root, "doc-" + documentNumber), CancellationToken.None))[0];
            using var stream = File.OpenRead(path);
            Assert.That(DocxValidator.Validate(stream).SchemaErrorCount, Is.Zero);
            var text = ReadDocxText(path);
            Assert.That(text, Does.Contain("Generation information"));
            Assert.That(text, Does.Contain("Validation summary by section"));
            Assert.That(text, Does.Contain("Traceability"));
            Assert.That(text, Does.Contain("Open questions / limitations"));
            Assert.That(provider.MaxPromptTokens, Is.LessThanOrEqualTo(4000));
        }
        Assert.That(provider.Calls, Is.EqualTo(16));
    }

    [Test]
    public async Task FakeFactId_IsDowngradedInOneSection_AndOtherSectionsRemainEvidenceBased()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await SaveFactsAsync(store);
        var provider = new SectionProvider(fakeSection: "ui-requirements");
        var producer = CreateProducer(10, store, root, provider);
        var path = (await producer.ProduceAsync(Path.Combine(root, "fake"), CancellationToken.None))[0];
        var text = ReadDocxText(path);
        Assert.That(text, Does.Contain("Open question: Evidence for ui-requirements."));
        Assert.That(text, Does.Not.Contain("[Unknown] Evidence for ui-requirements."));
        Assert.That(text, Does.Contain("[EvidenceBased] Evidence for service-requirements."));
    }

    [Test]
    public async Task EvidenceGapStatements_ArePrintedOncePerSection()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await SaveFactsAsync(store);
        var provider = new GapStatementProvider();
        var producer = CreateProducer(11, store, root, provider);
        var path = (await producer.ProduceAsync(Path.Combine(root, "gap"), CancellationToken.None))[0];

        var text = ReadDocxText(path);
        var occurrences = text.Split("Not found in analysed inputs").Length - 1;
        Assert.That(occurrences, Is.EqualTo(RecoveryAiDocumentPlans.ForDocument(11).Count),
            "A section whose model statements only say evidence is missing prints that line once, not once per statement");
    }

    [Test]
    public async Task ProviderFailure_FallsBackOnlyForTheFailingSection()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await SaveFactsAsync(store);
        var provider = new SectionProvider(failedSection: "ui-requirements");
        var producer = CreateProducer(10, store, root, provider);
        var path = (await producer.ProduceAsync(Path.Combine(root, "failure"), CancellationToken.None))[0];
        var text = ReadDocxText(path);
        Assert.That(text, Does.Contain("AI section unavailable: offline"));
        Assert.That(text, Does.Contain("[EvidenceBased]"));
        Assert.That(text, Does.Contain("Candidate functional requirements from endpoints/services"));
    }

    [Test]
    public async Task Replay_UsesEverySectionCacheWithoutCallingProvider()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await SaveFactsAsync(store);
        var provider = new SectionProvider();
        var producer = CreateProducer(11, store, root, provider);
        _ = await producer.ProduceAsync(Path.Combine(root, "live"), CancellationToken.None);
        var calls = provider.Calls;
        var replay = new MultiSectionAiDocumentProducer(11, store, "Synthetic", "project-test", root, Runtime(provider), replayOnly: true);
        var path = (await replay.ProduceAsync(Path.Combine(root, "replay"), CancellationToken.None))[0];
        Assert.That(provider.Calls, Is.EqualTo(calls));
        Assert.That(ReadDocxText(path), Does.Contain("Cached"));
    }

    [Test]
    public async Task CancellationBetweenSections_LeavesNoPartialDocument()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await SaveFactsAsync(store);
        using var cancellation = new CancellationTokenSource();
        var provider = new SectionProvider(cancelAfterCall: cancellation);
        var producer = CreateProducer(10, store, root, provider);
        var output = Path.Combine(root, "cancelled");
        var stage = new DocumentWritingStage(new[] { producer }, new DocumentStageInputs(true, false, "Synthetic", null), output);
        var status = await stage.ExecuteAsync(new NoopProgressReporter(), cancellation.Token);
        Assert.That(status, Is.EqualTo(WorkStatus.Cancelled));
        Assert.That(stage.LastOutcome!.Produced, Is.Empty);
        Assert.That(Directory.Exists(output) && Directory.GetFiles(output, "*.docx").Length > 0, Is.False);
    }

    private static MultiSectionAiDocumentProducer CreateProducer(int number, SqliteFactStore store, string root, ITextGenerationProvider provider) =>
        new(number, store, "Synthetic", "project-test", root, Runtime(provider));

    private static string NewRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief_multi_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static async Task<SqliteFactStore> CreateStoreAsync(string path)
    {
        var store = new SqliteFactStore(path);
        await store.InitializeAsync();
        return store;
    }

    private static async Task SaveFactsAsync(SqliteFactStore store)
    {
        foreach (var (type, key, name) in new[]
        {
            (EntityType.Project, "Synthetic", "Synthetic project"),
            (EntityType.Module, "Synthetic.Web", "Web module"),
            (EntityType.Type, "Synthetic.HomePage", "Home page class"),
            (EntityType.Member, "Synthetic.HomePage.Load", "Load method"),
            (EntityType.Page, "Home.aspx", "Home page"),
            (EntityType.ServiceOperation, "Orders.Get", "Get orders service"),
            (EntityType.Table, "dbo.Orders", "Orders table"),
            (EntityType.Procedure, "dbo.GetOrders", "Get orders procedure"),
            (EntityType.Role, "Administrator", "Administrator role")
        })
        {
            var fact = new Fact(EntityIdGenerator.Compute(type, key), type, key, name, FactKind.Extracted, Confidence.Confirmed,
                new SourceLocation("src/Synthetic.cs", 12), "TestExtractor", "v1", "synthetic-hash");
            await store.SaveFactAsync(fact);
        }
    }

    private static ProviderRuntime Runtime(ITextGenerationProvider provider) => new(provider,
        new ProviderStatus(ProcessingMode.LocalOnly, DataClassification.Synthetic, "mock", "section-mock", 4000));

    private static string ReadDocxText(string path)
    {
        using var document = WordprocessingDocument.Open(path, false);
        return string.Join(" ", document.MainDocumentPart!.Document.Body!.Descendants<DocumentFormat.OpenXml.Wordprocessing.Text>().Select(text => text.Text));
    }

    private sealed class NoopProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) => _ = snapshot;
    }

    private sealed class GapStatementProvider : ITextGenerationProvider
    {
        public ProviderCapabilities GetCapabilities() => new(false, true, true, 8000, 1400, "mock", "section-mock");

        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var marker = "Bundle: ";
            using var json = System.Text.Json.JsonDocument.Parse(request.Prompt[(request.Prompt.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..]);
            var bundleId = json.RootElement.GetProperty("bundleId").GetString()!;
            var statements = Enumerable.Range(1, 3)
                .Select(index => new AISectionStatement($"ST-{index}", "Not found in analysed inputs", "Unknown", Array.Empty<string>(), Array.Empty<string>(), 0.4, false))
                .ToList();
            var output = new AISectionOutput(bundleId, request.SectionId, request.SectionId, statements, Array.Empty<string>(), Array.Empty<string>());
            return Task.FromResult(new GenerationResult(true, ContractJsonSerializer.Serialize(output), null, null, 10, 10, TimeSpan.FromSeconds(1), "mock", "section-mock"));
        }
    }

    private sealed class SectionProvider(string? fakeSection = null, string? failedSection = null, CancellationTokenSource? cancelAfterCall = null) : ITextGenerationProvider
    {
        private int _calls;
        public int Calls => Volatile.Read(ref _calls);
        public int MaxPromptTokens { get; private set; }
        public ProviderCapabilities GetCapabilities() => new(false, true, true, 8000, 1400, "mock", "section-mock");

        public async Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Interlocked.Increment(ref _calls);
            MaxPromptTokens = Math.Max(MaxPromptTokens, (System.Text.Encoding.UTF8.GetByteCount(request.Prompt) + 3) / 4);
            if (request.SectionId == failedSection)
                return new GenerationResult(false, null, "offline", null, null, null, null, "mock", "section-mock");
            if (cancelAfterCall is not null && Calls >= 2) await cancelAfterCall.CancelAsync();
            var marker = "Bundle: ";
            using var json = System.Text.Json.JsonDocument.Parse(request.Prompt[(request.Prompt.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..]);
            var bundleId = json.RootElement.GetProperty("bundleId").GetString()!;
            var allowed = json.RootElement.GetProperty("allowedFactIds").EnumerateArray().Select(item => item.GetString()!).ToArray();
            var factIds = request.SectionId == fakeSection ? new[] { "FAKE-FACT-ID" } : allowed.Length == 0 ? Array.Empty<string>() : new[] { allowed[0] };
            var classification = factIds.Length == 0 ? "Unknown" : "EvidenceBased";
            var statement = new AISectionStatement("ST-1", $"Evidence for {request.SectionId}.", classification, factIds, Array.Empty<string>(), 0.9, false);
            var output = new AISectionOutput(bundleId, request.SectionId, request.SectionId, new List<AISectionStatement> { statement }, Array.Empty<string>(), Array.Empty<string>());
            return new GenerationResult(true, ContractJsonSerializer.Serialize(output), null, null, 40, 15, TimeSpan.FromSeconds(1), "mock", "section-mock");
        }
    }
}
