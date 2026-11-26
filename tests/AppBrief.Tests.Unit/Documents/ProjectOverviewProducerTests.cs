using System.Globalization;
using System.Text;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Providers;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Validation;
using AppBrief.FactStore.Storage;
using DocumentFormat.OpenXml.Packaging;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class ProjectOverviewProducerTests
{
    [Test]
    public async Task ValidOutput_WritesSchemaValidEditableDocxAndReplayUsesCacheWithoutCallingProvider()
    {
        var root = NewRoot();
        await using (var store = await CreateStoreAsync(Path.Combine(root, "facts.db")))
        {
                var fact = TestFact(EntityType.Project, "GoldenWebForms", "project/GOLDEN");
                await store.SaveFactAsync(fact);
                await store.SaveFactAsync(TestFact(EntityType.ConfigurationSetting, "ApiKey=CANARY-SECRET-123", "config/api-key"));
                var provider = new EvidenceProvider();
                var runtime = Runtime(provider);
                var producer = new ProjectOverviewDocumentProducer(store, "GoldenWebForms", "project-test", root, runtime);
                var firstPath = (await producer.ProduceAsync(Path.Combine(root, "run1"), CancellationToken.None))[0];
                AssertDocx(firstPath, contains: "[EvidenceBased]");
                Assert.That(provider.Calls, Is.EqualTo(1));
                Assert.That(Directory.GetFiles(Path.Combine(root, "outputs", "ai-cache"), "*.json"), Has.Length.EqualTo(1));
                Assert.That(provider.LastPrompt, Does.Not.Contain("CANARY-SECRET-123"));
                Assert.That(await File.ReadAllTextAsync(Directory.GetFiles(Path.Combine(root, "outputs", "ai-cache"), "*.json")[0]), Does.Not.Contain("CANARY-SECRET-123"));
                Assert.That(ReadDocxText(firstPath), Does.Not.Contain("CANARY-SECRET-123"));
                Assert.That(ReadDocxText(firstPath), Does.Contain("Deliverable ID: D01"));
                Assert.That(ReadDocxText(firstPath), Does.Contain("Bundle hash"));
                Assert.That(ReadDocxText(firstPath), Does.Contain("Prompt template"));

                var replay = new ProjectOverviewDocumentProducer(store, "GoldenWebForms", "project-test", root, runtime, replayOnly: true);
                var replayPath = (await replay.ProduceAsync(Path.Combine(root, "run2"), CancellationToken.None))[0];
                AssertDocx(replayPath, contains: "Cached");
                Assert.That(provider.Calls, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task FailedProvider_ProducesExtractedOnlyFallbackWithVisibleReasonAndNoAIGeneratedClaim()
    {
        var root = NewRoot();
        await using (var store = await CreateStoreAsync(Path.Combine(root, "facts.db")))
        {
                await store.SaveFactAsync(TestFact(EntityType.Project, "GoldenWebForms", "project/GOLDEN"));
                var producer = new ProjectOverviewDocumentProducer(store, "GoldenWebForms", "project-test", root, Runtime(new EvidenceProvider(fail: true)));
                var path = (await producer.ProduceAsync(Path.Combine(root, "run"), CancellationToken.None))[0];
                var text = ReadDocxText(path);
                using var stream = File.OpenRead(path);
                Assert.Multiple(() =>
                {
                    Assert.That(DocxValidator.Validate(stream).SchemaErrorCount, Is.Zero);
                    Assert.That(text, Does.Contain("AI section unavailable"));
                    Assert.That(text, Does.Contain("[Extracted]"));
                    Assert.That(text, Does.Not.Contain("[AIInference]"));
                    Assert.That(text, Does.Not.Contain("[EvidenceBased]"));
                });
        }
    }

    [Test]
    public async Task FakeFactId_IsDowngradedAndWrongAnchor_IsFlagged()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await store.SaveFactAsync(TestFact(EntityType.Table, "Orders", "dbo.Orders"));
        foreach (var mode in new[] { "fake", "anchor" })
        {
            var producer = new ProjectOverviewDocumentProducer(store, "GoldenWebForms", "project-test", root, Runtime(new EvidenceProvider(scenario: mode)));
            var path = (await producer.ProduceAsync(Path.Combine(root, mode), CancellationToken.None))[0];
            var text = ReadDocxText(path);
            Assert.That(text, Does.Contain("Unknown / NeedsReview"));
            Assert.That(text, Does.Not.Contain("[EvidenceBased]"));
            if (mode == "anchor") Assert.That(text, Does.Contain("ANCHOR_MISMATCH"));
        }
    }

    [Test]
    public async Task ReplayMiss_UsesFallbackAndMakesNoProviderCall()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await store.SaveFactAsync(TestFact(EntityType.Project, "GoldenWebForms", "project/GOLDEN"));
        var provider = new EvidenceProvider();
        var producer = new ProjectOverviewDocumentProducer(store, "GoldenWebForms", "project-test", root, Runtime(provider), replayOnly: true);
        var path = (await producer.ProduceAsync(Path.Combine(root, "replay-miss"), CancellationToken.None))[0];
        Assert.That(ReadDocxText(path), Does.Contain("replay cache miss"));
        Assert.That(provider.Calls, Is.Zero);
    }

    [Test]
    public async Task LocalOnlyBlocksCloudProfileBeforeOutboundRequest()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await store.SaveFactAsync(TestFact(EntityType.Project, "GoldenWebForms", "project/GOLDEN"));
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var cloudProfile = new ProviderProfile("cloud-test", "mock", new Uri("https://example.invalid"), "mock-model", "TEST_API_KEY", true, "synthetic test");
        var gated = ProviderAccessGate.Create(cloudProfile, ProjectProcessingPolicy.Default, client);
        var producer = new ProjectOverviewDocumentProducer(store, "GoldenWebForms", "project-test", root, gated);
        var path = (await producer.ProduceAsync(Path.Combine(root, "blocked"), CancellationToken.None))[0];
        Assert.That(handler.RequestCount, Is.Zero);
        Assert.That(ReadDocxText(path), Does.Contain("AI section unavailable"));
    }

    [Test]
    public void Bundle_IsDeterministicBoundedAndMasksSecretNames()
    {
        var fact = TestFact(EntityType.ConfigurationSetting, "ApiKey=CANARY-SECRET-123", "config/api-key");
        var now = DateTimeOffset.Parse("2026-11-26T00:00:00Z", CultureInfo.InvariantCulture);
        var first = ProjectOverviewDocumentProducer.BuildBundle(new[] { fact }, "project-test", 300, now);
        var second = ProjectOverviewDocumentProducer.BuildBundle(new[] { fact }, "project-test", 300, now);
        Assert.Multiple(() =>
        {
            Assert.That(first.BundleId, Is.EqualTo(second.BundleId));
            Assert.That(first.AllowedFactIds, Is.EqualTo(new[] { fact.Id.Value }));
            Assert.That(Encoding.UTF8.GetByteCount(ContractJsonSerializer.Serialize(first)) / 4, Is.LessThanOrEqualTo(first.MaxInputTokens));
            Assert.That(ContractJsonSerializer.Serialize(first), Does.Not.Contain("CANARY-SECRET-123"));
        });
    }

    [Test]
    public async Task ProviderBudgets_BoundPromptsPreserveOrderingAndReportOmittedFacts()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        var now = DateTimeOffset.Parse("2026-11-26T00:00:00Z", CultureInfo.InvariantCulture);
        var facts = Enumerable.Range(0, 80)
            .Select(index => TestFact(EntityType.ConfigurationSetting, $"setting-{index:D3}-" + new string('x', 400), $"settings/{index:D3}"))
            .ToList();
        foreach (var fact in facts) await store.SaveFactAsync(fact);

        var ordered = ProjectOverviewDocumentProducer.BuildBundle(facts, "project-test", 4000, now);
        var reversed = ProjectOverviewDocumentProducer.BuildBundle(facts.AsEnumerable().Reverse().ToList(), "project-test", 4000, now);
        Assert.That(ordered.AllowedFactIds, Is.EqualTo(reversed.AllowedFactIds));
        Assert.That(ordered.BundleId, Is.EqualTo(reversed.BundleId));

        var localProvider = new EvidenceProvider();
        var local = new ProjectOverviewDocumentProducer(store, "GoldenWebForms", "project-test", root, Runtime(localProvider, 4000));
        var localPath = (await local.ProduceAsync(Path.Combine(root, "ollama"), CancellationToken.None))[0];
        var cloudProvider = new EvidenceProvider();
        var cloud = new ProjectOverviewDocumentProducer(store, "GoldenWebForms", "project-test", root, Runtime(cloudProvider, 8000));
        _ = await cloud.ProduceAsync(Path.Combine(root, "cloud"), CancellationToken.None);
        await TestContext.Out.WriteLineAsync($"ollama profile fixture prompt: {localProvider.EstimatedPromptTokens}/4000 tokens; cloud profile fixture prompt: {cloudProvider.EstimatedPromptTokens}/8000 tokens; omitted facts: {facts.Count - localProvider.FactCount}");

        Assert.Multiple(() =>
        {
            Assert.That(localProvider.EstimatedPromptTokens, Is.LessThanOrEqualTo(4000));
            Assert.That(cloudProvider.EstimatedPromptTokens, Is.LessThanOrEqualTo(8000));
            Assert.That(localProvider.FactCount, Is.LessThan(facts.Count));
            Assert.That(cloudProvider.FactCount, Is.GreaterThan(localProvider.FactCount));
            Assert.That(ReadDocxText(localPath), Does.Contain("Facts omitted by input budget"));
        });
    }

    private static string NewRoot()
    {
        var path = Path.Combine(Path.GetTempPath(), "AppBrief_D01_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static async Task<SqliteFactStore> CreateStoreAsync(string path)
    {
        var store = new SqliteFactStore(path);
        await store.InitializeAsync();
        return store;
    }

    private static Fact TestFact(EntityType type, string name, string key) => new(
        EntityIdGenerator.Compute(type, key), type, key, name, FactKind.Extracted, Confidence.Confirmed,
        new SourceLocation("src/project.cs", 5), "TestExtractor", "v1", "testhash");

    private static ProviderRuntime Runtime(ITextGenerationProvider provider, int maxInputTokens = 8000) => new(provider,
        new ProviderStatus(ProcessingMode.LocalOnly, DataClassification.Synthetic, "mock", "mock-test", maxInputTokens));

    private static void AssertDocx(string path, string contains)
    {
        using var stream = File.OpenRead(path);
        Assert.That(DocxValidator.Validate(stream).SchemaErrorCount, Is.Zero);
        Assert.That(ReadDocxText(path), Does.Contain(contains));
        Assert.That(ReadDocxText(path), Does.Contain("Validation summary"));
        Assert.That(ReadDocxText(path), Does.Contain("Traceability appendix"));
    }

    private static string ReadDocxText(string path)
    {
        using var document = WordprocessingDocument.Open(path, false);
        return string.Join(" ", document.MainDocumentPart!.Document.Body!.Descendants<DocumentFormat.OpenXml.Wordprocessing.Text>().Select(text => text.Text));
    }

    private sealed class EvidenceProvider(bool fail = false, string scenario = "valid") : ITextGenerationProvider
    {
        private int _calls;
        public int Calls => Volatile.Read(ref _calls);
        public string? LastPrompt { get; private set; }
        public int EstimatedPromptTokens { get; private set; }
        public int FactCount { get; private set; }
        public ProviderCapabilities GetCapabilities() => new(false, true, true, 8000, 1400, "mock", "mock-test");
        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            LastPrompt = request.Prompt;
            EstimatedPromptTokens = (request.Prompt.Length + 3) / 4;
            if (fail) return Task.FromResult(new GenerationResult(false, null, "SERVER_UNAVAILABLE", "offline", null, null, TimeSpan.Zero, "mock", "mock-test"));
            var marker = "Bundle: ";
            var start = request.Prompt.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
            using var parsed = System.Text.Json.JsonDocument.Parse(request.Prompt[start..]);
            FactCount = parsed.RootElement.GetProperty("facts").GetArrayLength();
            var bundleId = parsed.RootElement.GetProperty("bundleId").GetString()!;
            var factId = scenario == "fake" ? "FAKE-FACT-ID" : parsed.RootElement.GetProperty("allowedFactIds")[0].GetString()!;
            var statement = scenario == "anchor" ? "The Customers table stores CustomerId." : "The analysed application includes a project entry.";
            var result = new AISectionOutput(bundleId, request.SectionId, "Project overview",
                new List<AISectionStatement> { new("ST-1", statement, "EvidenceBased", new[] { factId }, Array.Empty<string>(), 0.9, false) },
                Array.Empty<string>(), Array.Empty<string>());
            return Task.FromResult(new GenerationResult(true, ContractJsonSerializer.Serialize(result), null, null, 50, 18, TimeSpan.Zero, "mock", "mock-test"));
        }
    }
}
