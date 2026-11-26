using System.IO;
using System.Linq;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Documents;
using AppBrief.Documents.Catalog;
using NUnit.Framework;

namespace AppBrief.Tests.App;

/// <summary>
/// Plan screen catalog: counts, truthful document status, no layer codes in user-facing text and the
/// supplied-document note (FR-GEN-02).
/// </summary>
[TestFixture]
public sealed class PlanCatalogTests
{
    private static readonly string[] LayerCodes = { "L0", "L1", "L2", "L3", "L4" };
    private static readonly int[] RegisteredDocuments = { 1, 2, 3, 4, 5, 10, 11, 12, 15, 16 };

    [Test]
    public void Catalog_HasSixteenDocumentsAndTwentyTwoDiagrams_InNumberOrder()
    {
        Assert.That(DeliverableCatalog.Documents.Count, Is.EqualTo(16));
        Assert.That(DeliverableCatalog.Documents.Select(item => item.Id), Is.EqualTo(Enumerable.Range(1, 16)));
        Assert.That(DeliverableCatalog.Diagrams.Count, Is.EqualTo(22));
    }

    [Test]
    public void Registry_RegistersPhaseOneDocuments()
    {
        Assert.That(DocumentGeneratorRegistry.RegisteredDocumentIds, Is.EqualTo(RegisteredDocuments));
        Assert.That(DocumentGeneratorRegistry.RequirementFor(1), Is.EqualTo(DocumentInputRequirement.SourceCode));
        Assert.That(DocumentGeneratorRegistry.RequirementFor(2), Is.EqualTo(DocumentInputRequirement.Database));
        Assert.That(DocumentGeneratorRegistry.RequirementFor(3), Is.EqualTo(DocumentInputRequirement.SourceCode));
        Assert.That(DocumentGeneratorRegistry.RequirementFor(4), Is.EqualTo(DocumentInputRequirement.SourceCode));
        Assert.That(DocumentGeneratorRegistry.RequirementFor(5), Is.EqualTo(DocumentInputRequirement.SourceCode));
        Assert.That(DocumentGeneratorRegistry.RequirementFor(15), Is.EqualTo(DocumentInputRequirement.None));
        Assert.That(DocumentGeneratorRegistry.IsRegistered(6), Is.False);
    }

    [Test]
    public void Status_IsDerivedFromTheRegistryAndTheInputs()
    {
        using var harness = new TestHarness();
        var plan = new AnalysisPlanViewModel(harness.ViewModel);

        Assert.That(Row(plan, 1).Status, Is.EqualTo("Needs source code"));
        Assert.That(Row(plan, 1).NeedsInput, Is.True);
        Assert.That(Row(plan, 2).Status, Is.EqualTo("Needs a database"));
        Assert.That(Row(plan, 3).Status, Is.EqualTo("Needs source code"));
        Assert.That(Row(plan, 6).Status, Is.EqualTo("Later release"));
        Assert.That(Row(plan, 6).IsLater, Is.True);
        Assert.That(plan.DocumentsTitle, Is.EqualTo("Documents - 2 now, 14 in later releases"));
    }

    [Test]
    public async Task Status_BecomesWillBeProduced_WhenTheSourceInputIsValid()
    {
        using var harness = new TestHarness();
        var plan = new AnalysisPlanViewModel(harness.ViewModel);
        harness.ViewModel.SourceRoot = harness.CreateFolder("source");

        await harness.ViewModel.ScanSourceAsync();
        plan.Refresh();

        Assert.That(harness.ViewModel.HasValidCodeInput, Is.True);
        Assert.That(Row(plan, 1).Status, Is.EqualTo("Will be produced"));
        Assert.That(Row(plan, 1).WillBeProduced, Is.True);
        Assert.That(plan.DocumentsTitle, Is.EqualTo("Documents - 9 now, 7 in later releases"));
    }

    [Test]
    public void Plan_ShowsNoLayerCodes()
    {
        using var harness = new TestHarness();
        var plan = new AnalysisPlanViewModel(harness.ViewModel);

        var visibleText = plan.Documents.SelectMany(row => new[] { row.Title, row.Status, row.BuiltFrom, row.Pack })
            .Concat(plan.Diagrams.Select(row => row.Name))
            .Concat(plan.Stats.Select(row => row.Label))
            .Concat(plan.Checklist.Select(row => row.Label + " " + row.Hint));

        foreach (var text in visibleText)
        {
            foreach (var code in LayerCodes)
            {
                Assert.That(text.Contains(code, StringComparison.Ordinal), Is.False, $"'{text}' shows the layer code {code}");
            }
        }
    }

    [Test]
    public async Task SuppliedDocumentNote_AppearsOnlyWhenFilesAreSaved()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.ProjectName = "Contoso";
        viewModel.WorkspaceFolder = harness.CreateFolder("project");
        viewModel.CreateProject();
        var plan = new AnalysisPlanViewModel(viewModel);

        Assert.That(plan.HasSuppliedNote, Is.False);

        var source = Path.Combine(harness.CreateFolder("docs"), "test-cases.xlsx");
        await File.WriteAllTextAsync(source, "cases");
        await viewModel.AddSuppliedFilesAsync(new[] { source });
        plan.Refresh();

        Assert.That(plan.HasSuppliedNote, Is.True);
        Assert.That(plan.SuppliedNote, Does.Contain("1 of your documents"));
        Assert.That(Row(plan, 10).UsesSupplied, Is.True);
    }

    private static PlanDocumentRow Row(AnalysisPlanViewModel plan, int number) =>
        plan.Documents.Single(row => row.Number == number);
}
