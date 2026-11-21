using AppBrief.Contracts.Analysis;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Engine;
using AppBrief.Documents.Exporters;
using AppBrief.Extractors.Code.Analyzers;
using AppBrief.Extractors.Database.Analyzers;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Engine;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class PlaceholderContractTests
{
    [Test]
    public void SqliteFactStorePlaceholder_ThrowsNotSupportedExceptionWithMilestone()
    {
        var placeholder = new SqliteFactStorePlaceholder();
        var ex = Assert.ThrowsAsync<NotSupportedException>(async () => await placeholder.GetByIdAsync(new EntityId("test")));
        Assert.That(ex!.Message, Does.Contain("Milestone M2"));
    }

    [Test]
    public void PipelineEnginePlaceholder_ThrowsNotSupportedExceptionWithMilestone()
    {
        var placeholder = new PipelineEnginePlaceholder();
        var ex = Assert.Throws<NotSupportedException>(() => placeholder.Execute());
        Assert.That(ex!.Message, Does.Contain("Milestone M2"));
    }

    [Test]
    public void CodeExtractorPlaceholder_ThrowsNotSupportedExceptionWithMilestone()
    {
        var placeholder = new CodeExtractorPlaceholder();
        var ex = Assert.ThrowsAsync<NotSupportedException>(async () =>
            await placeholder.DetectAsync(new AnalysisContext("path", new HashSet<string>())));
        Assert.That(ex!.Message, Does.Contain("Milestone M4"));
    }

    [Test]
    public void DatabaseExtractorPlaceholder_ThrowsNotSupportedExceptionWithMilestone()
    {
        var placeholder = new DatabaseExtractorPlaceholder();
        var ex = Assert.ThrowsAsync<NotSupportedException>(async () =>
            await placeholder.DetectAsync(new AnalysisContext("path", new HashSet<string>())));
        Assert.That(ex!.Message, Does.Contain("Milestone M3"));
    }

    [Test]
    public void DiagramLayoutPlaceholder_ThrowsNotSupportedExceptionWithMilestone()
    {
        var placeholder = new DiagramLayoutPlaceholder();
        var graph = new DiagramGraph("Title", "Caption", "Alt", Array.Empty<DiagramNode>(), Array.Empty<DiagramEdge>(), Array.Empty<DiagramGroup>());
        var ex = Assert.ThrowsAsync<NotSupportedException>(async () => await placeholder.ComputeLayoutAsync(graph));
        Assert.That(ex!.Message, Does.Contain("Milestone M1"));
    }

    [Test]
    public void DocumentExporterPlaceholder_ThrowsNotSupportedExceptionWithMilestone()
    {
        var placeholder = new DocumentExporterPlaceholder();
        var options = new ExportOptions("out", ExportFormat.Markdown);
        var ex = Assert.ThrowsAsync<NotSupportedException>(async () => await placeholder.ExportAsync(1, options));
        Assert.That(ex!.Message, Does.Contain("Milestone M5"));
    }
}
