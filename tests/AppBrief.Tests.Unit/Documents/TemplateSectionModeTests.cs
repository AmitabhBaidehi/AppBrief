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
public sealed class TemplateSectionModeTests
{
    private static readonly string[] HldTableSectionIds = { "components", "data-integrations", "deployment-config" };
    private static readonly string[] LldTableSectionIds = { "modules", "classes-services", "data-access" };
    private static readonly string[] SingleFactId = { "F1" };

    [Test]
    public void HldAndLld_DeclareThreeDeterministicTableSectionsEach()
    {
        var hld = RecoveryAiDocumentPlans.ForDocument(11);
        var lld = RecoveryAiDocumentPlans.ForDocument(12);

        Assert.Multiple(() =>
        {
            Assert.That(hld, Has.Count.EqualTo(5));
            Assert.That(lld, Has.Count.EqualTo(5));
            Assert.That(hld.Where(plan => plan.Mode == SectionRenderMode.Table).Select(plan => plan.SectionId),
                Is.EqualTo(HldTableSectionIds));
            Assert.That(lld.Where(plan => plan.Mode == SectionRenderMode.Table).Select(plan => plan.SectionId),
                Is.EqualTo(LldTableSectionIds));
            Assert.That(RecoveryAiDocumentPlans.ForDocument(10).Count(plan => plan.Mode == SectionRenderMode.Table), Is.Zero);
            Assert.That(hld.Concat(lld).Where(plan => plan.Mode == SectionRenderMode.Table).All(plan => plan.TableColumns is { Count: 4 }), Is.True);
        });
    }

    [Test]
    public async Task TableSections_AreRenderedFromFacts_WithoutProviderCalls()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await SaveFactsAsync(store);
        var provider = new StatementProvider("Evidence statement for the section.");
        var producer = new MultiSectionAiDocumentProducer(
            11, store, "Synthetic", "project-test", root, Runtime(provider), deterministicSections: true);

        var path = (await producer.ProduceAsync(Path.Combine(root, "deterministic"), CancellationToken.None))[0];
        var text = ReadDocxText(path);

        Assert.Multiple(() =>
        {
            Assert.That(provider.Calls, Is.EqualTo(2));
            Assert.That(text, Does.Contain("Components and project dependencies"));
            Assert.That(text, Does.Contain("Data stores and integrations"));
            Assert.That(text, Does.Contain("Deployment and configuration assumptions"));
            Assert.That(text, Does.Contain("Synthetic.Web"));
            Assert.That(text, Does.Contain("dbo.Orders"));
            Assert.That(text, Does.Contain("Deterministic"));
        });
    }

    [Test]
    public async Task NarrativeStyleGate_RemovesFillerStatements()
    {
        var root = NewRoot();
        await using var store = await CreateStoreAsync(Path.Combine(root, "facts.db"));
        await SaveFactsAsync(store);
        var provider = new StatementProvider("In today's fast-paced market the robust platform is seamless.");
        var producer = new MultiSectionAiDocumentProducer(
            11, store, "Synthetic", "project-test", root, Runtime(provider), deterministicSections: true);

        var text = ReadDocxText((await producer.ProduceAsync(Path.Combine(root, "style"), CancellationToken.None))[0]);

        Assert.Multiple(() =>
        {
            Assert.That(text, Does.Not.Contain("fast-paced"));
            Assert.That(text, Does.Not.Contain("seamless"));
            Assert.That(text, Does.Not.Contain("Removed by style gate"));
        });
    }

    [Test]
    public void StyleGate_KeepsPlainEngineeringSentences()
    {
        var statements = new List<AISectionStatement>
        {
            new("ST-1", "OrderService.Load calls dbo.GetOrders inside an explicit transaction.", "EvidenceBased", SingleFactId, Array.Empty<string>(), 0.9, false)
        };

        Assert.That(NarrativeStyleGate.Check(statements), Is.Empty);
    }

    private static string NewRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief_template_" + Guid.NewGuid().ToString("N"));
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
            (EntityType.Table, "dbo.Orders", "Orders table"),
            (EntityType.Procedure, "dbo.GetOrders", "Get orders procedure"),
            (EntityType.ConfigurationSetting, "app:timeout", "Request timeout setting")
        })
        {
            var fact = new Fact(EntityIdGenerator.Compute(type, key), type, key, name, FactKind.Extracted, Confidence.Confirmed,
                new SourceLocation("src/Synthetic.cs", 12), "TestExtractor", "v1", "synthetic-hash");
            await store.SaveFactAsync(fact);
        }
    }

    private static ProviderRuntime Runtime(ITextGenerationProvider provider) => new(provider,
        new ProviderStatus(ProcessingMode.LocalOnly, DataClassification.Synthetic, "mock", "template-mock", 4000));

    private static string ReadDocxText(string path)
    {
        using var document = WordprocessingDocument.Open(path, false);
        return string.Join(" ", document.MainDocumentPart!.Document.Body!.Descendants<DocumentFormat.OpenXml.Wordprocessing.Text>().Select(text => text.Text));
    }

    private sealed class StatementProvider(string statementText) : ITextGenerationProvider
    {
        private int _calls;
        public int Calls => Volatile.Read(ref _calls);
        public ProviderCapabilities GetCapabilities() => new(false, true, true, 8000, 1400, "mock", "template-mock");

        public async Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Interlocked.Increment(ref _calls);
            await Task.Yield();
            var marker = "Bundle: ";
            using var json = System.Text.Json.JsonDocument.Parse(request.Prompt[(request.Prompt.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..]);
            var bundleId = json.RootElement.GetProperty("bundleId").GetString()!;
            var allowed = json.RootElement.GetProperty("allowedFactIds").EnumerateArray().Select(item => item.GetString()!).ToArray();
            var factIds = allowed.Length == 0 ? Array.Empty<string>() : new[] { allowed[0] };
            var statement = new AISectionStatement("ST-1", statementText, factIds.Length == 0 ? "Unknown" : "EvidenceBased", factIds, Array.Empty<string>(), 0.9, false);
            var output = new AISectionOutput(bundleId, request.SectionId, request.SectionId, new List<AISectionStatement> { statement }, Array.Empty<string>(), Array.Empty<string>());
            return new GenerationResult(true, ContractJsonSerializer.Serialize(output), null, null, 40, 15, TimeSpan.FromSeconds(1), "mock", "template-mock");
        }
    }
}
