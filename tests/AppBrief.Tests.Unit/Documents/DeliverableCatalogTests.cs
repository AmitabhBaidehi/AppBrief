using AppBrief.Contracts.Documents;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

/// <summary>
/// The deliverable catalog shown to the user: 16 documents, 22 diagram types and 6 packs (FR-GEN-02, SRS 8 and 9).
/// </summary>
[TestFixture]
public sealed class DeliverableCatalogTests
{
    private static readonly int[] ExpectedAvailableDocuments = { 1, 2, 3, 4, 5, 10, 11, 12, 15, 16 };

    [Test]
    public void Documents_AreSixteen_NumberedInGenerationOrder()
    {
        var documents = DeliverableCatalog.Documents;

        Assert.That(documents.Count, Is.EqualTo(16));
        Assert.That(documents.Select(d => d.Id).ToList(), Is.EqualTo(Enumerable.Range(1, 16).ToList()));
        Assert.That(documents.Select(d => d.Title).Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(16));

        foreach (var document in documents)
        {
            Assert.That(document.Title, Is.Not.Empty);
            Assert.That(document.Content, Is.Not.Empty);
            Assert.That(document.BuiltFrom, Is.Not.Empty);
            Assert.That(document.Method, Is.Not.Empty);
            Assert.That(document.Phase, Is.Not.Empty);
        }
    }

    [Test]
    public void Documents_DependenciesPointOnlyToEarlierDocuments()
    {
        var ids = DeliverableCatalog.Documents.Select(d => d.Id).ToHashSet();

        foreach (var document in DeliverableCatalog.Documents)
        {
            foreach (var dependency in document.DependsOn)
            {
                Assert.That(ids, Does.Contain(dependency), $"Document {document.Id} depends on unknown document {dependency}");
                Assert.That(dependency, Is.LessThan(document.Id), $"Document {document.Id} depends on a later document {dependency}");
            }
        }
    }

    [Test]
    public void Diagrams_AreTwentyTwo_WithUniqueIdsAndNames()
    {
        var diagrams = DeliverableCatalog.Diagrams;

        Assert.That(diagrams.Count, Is.EqualTo(22));
        Assert.That(diagrams.Select(d => d.Id).Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(22));
        Assert.That(diagrams.Select(d => d.Name).Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(22));

        foreach (var diagram in diagrams)
        {
            Assert.That(diagram.Shows, Is.Not.Empty);
            Assert.That(diagram.BuiltFrom, Is.Not.Empty);
            Assert.That(diagram.Phase, Does.StartWith("P"));
        }
    }

    [Test]
    public void Packs_AreSix_AndReferenceExistingDocuments()
    {
        var ids = DeliverableCatalog.Documents.Select(d => d.Id).ToHashSet();

        Assert.That(DeliverableCatalog.Packs.Count, Is.EqualTo(6));
        Assert.That(DeliverableCatalog.Packs.Select(p => p.Id).Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(6));

        foreach (var pack in DeliverableCatalog.Packs)
        {
            Assert.That(pack.DocumentIds, Is.Not.Empty);
            Assert.That(pack.DocumentIds.All(ids.Contains), Is.True, $"Pack '{pack.Id}' references an unknown document");
        }
    }

    [Test]
    public void Availability_ListsOnlyDocumentsWithAGenerator()
    {
        Assert.That(DeliverableCatalog.AvailableDocumentIds, Is.EqualTo(ExpectedAvailableDocuments));

        foreach (var document in DeliverableCatalog.Documents)
        {
            Assert.That(
                DeliverableCatalog.IsAvailable(document.Id),
                Is.EqualTo(ExpectedAvailableDocuments.Contains(document.Id)),
                $"Availability for document {document.Id} does not match the registered generators");
        }
    }
}
