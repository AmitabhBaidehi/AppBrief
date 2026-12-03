using AppBrief.Contracts.Facts;
using AppBrief.Documents.Context;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class ContextPackBuilderTests
{
    [Test]
    public void PrioritizeFacts_PlacesCoreAndSuppliedDocsFirst_AndRoundRobinsModules()
    {
        var facts = new List<Fact>
        {
            MakeFact(EntityType.Type, "Alpha1", "ModA/Alpha1.cs"),
            MakeFact(EntityType.Type, "Alpha2", "ModA/Alpha2.cs"),
            MakeFact(EntityType.Type, "Beta1", "ModB/Beta1.cs"),
            MakeFact(EntityType.Document, "Spec.md", "docs/Spec.md"),
            MakeFact(EntityType.Project, "MyApp", "MyApp.csproj")
        };

        var ordered = ContextPackBuilder.PrioritizeFacts(facts);

        Assert.That(ordered[0].Type, Is.EqualTo(EntityType.Project));
        Assert.That(ordered[1].Type, Is.EqualTo(EntityType.Document));
        // Round-robin: ModA first item, then ModB first item, then ModA second item.
        Assert.That(ordered[2].Name, Is.EqualTo("Alpha1"));
        Assert.That(ordered[3].Name, Is.EqualTo("Beta1"));
        Assert.That(ordered[4].Name, Is.EqualTo("Alpha2"));
    }

    [Test]
    public void PartitionIntoChunks_SplitsLargeFactSetWithinBudget()
    {
        var facts = Enumerable.Range(1, 30)
            .Select(i => MakeFact(EntityType.Type, $"Service{i:D2}", $"Module{i % 3}/Service{i:D2}.cs"))
            .ToList();

        var chunks = ContextPackBuilder.PartitionIntoChunks(facts, maxTokensPerChunk: 400, "Codebase");

        Assert.That(chunks.Count, Is.GreaterThan(1));
        Assert.That(chunks.Sum(c => c.Facts.Count), Is.EqualTo(30));
        Assert.That(chunks.All(c => c.TotalChunks == chunks.Count), Is.True);
    }

    [Test]
    public void ToEvidenceFact_ExtractsAttributeHighlightsAndMasksSecrets()
    {
        var fact = new Fact(
            EntityIdGenerator.Compute(EntityType.Document, "supplied:notes.md"),
            EntityType.Document,
            "supplied:notes.md",
            "Architecture Notes",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "docs/notes.md"),
            "SuppliedDocumentParser",
            "1.0",
            "hash",
            "{\"summary\":\"Password=SuperSecret123! handles billing\"}");

        var evidence = ContextPackBuilder.ToEvidenceFact(fact);

        Assert.That(evidence.Summary, Does.Not.Contain("SuperSecret123!"));
        Assert.That(evidence.Summary, Does.Contain("summary:"));
    }

    private static Fact MakeFact(EntityType type, string name, string filePath) => new(
        EntityIdGenerator.Compute(type, $"{type}:{name}"),
        type,
        $"{type}:{name}",
        name,
        FactKind.Extracted,
        Confidence.Confirmed,
        new SourceLocation(FilePath: filePath),
        "UnitTest",
        "1.0",
        "hash");
}
