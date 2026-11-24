using System.IO;
using System.Linq;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Documents.Catalog;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace AppBrief.Tests.App;

/// <summary>
/// Supplied documents live in the project file and are edited on the Inputs screen only; document availability
/// comes from the generator registry for the Plan and Documents screens alike (FR-INP-06, FR-GEN-02).
/// </summary>
[TestFixture]
public sealed class SingleSourceOfTruthTests
{
    private static readonly string[] ExpectedFileNames = { "requirements.md", "cases.xlsx" };

    private string _root = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "AppBrief_SingleSource_" + Guid.NewGuid().ToString("N"));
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
    public async Task InputsList_EqualsThePersistedList_AfterReopeningTheProject()
    {
        var projectFolder = Path.Combine(_root, "project");
        Directory.CreateDirectory(projectFolder);
        var supplied = Path.Combine(_root, "supplied");
        Directory.CreateDirectory(supplied);
        var first = Path.Combine(supplied, "requirements.md");
        var second = Path.Combine(supplied, "cases.xlsx");
        await File.WriteAllTextAsync(first, "requirements").ConfigureAwait(false);
        await File.WriteAllTextAsync(second, "cases").ConfigureAwait(false);

        var preferences = Path.Combine(_root, "prefs");

        using (var provider = CompositionRoot.BuildServiceProvider(preferences))
        {
            var inputs = provider.GetRequiredService<InputsViewModel>();
            inputs.ProjectName = "Contoso";
            inputs.WorkspaceFolder = projectFolder;
            inputs.CreateProject();

            var chosen = new List<string> { first, second };
            await inputs.AddSuppliedFilesAsync(chosen).ConfigureAwait(false);

            Assert.That(inputs.SuppliedDocuments.Select(row => row.Entry.OriginalFileName),
                Is.EqualTo(ExpectedFileNames));
        }

        using (var reopenedProvider = CompositionRoot.BuildServiceProvider(preferences))
        {
            var reopened = reopenedProvider.GetRequiredService<InputsViewModel>();
            reopened.WorkspaceFolder = projectFolder;
            reopened.OpenProject();

            Assert.That(reopened.SuppliedDocuments.Select(row => row.Entry.OriginalFileName),
                Is.EqualTo(ExpectedFileNames),
                "The Inputs list must equal the persisted list after reopening the project");
        }
    }

    [Test]
    public void PlanAndDocuments_ShowIdenticalAvailability_ForEveryDocument()
    {
        using var provider = CompositionRoot.BuildServiceProvider(Path.Combine(_root, "prefs"));

        var documents = provider.GetRequiredService<DocumentsViewModel>();
        var plan = provider.GetRequiredService<AnalysisPlanViewModel>();

        Assert.That(
            documents.Documents.Where(row => row.IsReady).Select(row => row.Number),
            Is.EqualTo(DocumentGeneratorRegistry.RegisteredDocumentIds));

        foreach (var row in documents.Documents)
        {
            var planRow = plan.Documents.Single(item => item.Number == row.Number);
            Assert.That(
                planRow.IsLater,
                Is.EqualTo(!DocumentGeneratorRegistry.IsRegistered(row.Number)),
                $"Plan and Documents disagree about document {row.Number}");
            Assert.That(row.IsReady, Is.EqualTo(DocumentGeneratorRegistry.IsRegistered(row.Number)));
        }
    }
}
