using System.IO;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Workspace;
using NUnit.Framework;

namespace AppBrief.Tests.App;

/// <summary>
/// Supplied-document rows on the Inputs screen: counter text, rejection messages and persistence
/// (FR-INP-06).
/// </summary>
[TestFixture]
public sealed class SuppliedDocumentsViewModelTests
{
    [Test]
    public async Task Add_ShowsCounterAndRows_AndSavesTheProject()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        var projectFolder = harness.CreateFolder("project");
        viewModel.ProjectName = "Contoso";
        viewModel.WorkspaceFolder = projectFolder;
        viewModel.CreateProject();

        var source = Path.Combine(harness.CreateFolder("docs"), "user-manual.docx");
        await File.WriteAllTextAsync(source, "manual");

        Assert.That(viewModel.SuppliedCountText, Is.EqualTo("0 of 15 files"));

        await viewModel.AddSuppliedFilesAsync(new[] { source });

        Assert.That(viewModel.SuppliedDocuments.Count, Is.EqualTo(1));
        Assert.That(viewModel.SuppliedCountText, Is.EqualTo("1 of 15 files"));
        Assert.That(viewModel.HasSuppliedDocuments, Is.True);
        Assert.That(viewModel.SuppliedStatusText, Does.Contain("Saved 1"));

        var saved = harness.Workspace.ReadProjectFile(projectFolder).SuppliedDocuments;
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Count, Is.EqualTo(1));
        Assert.That(saved[0].OriginalFileName, Is.EqualTo("user-manual.docx"));
        Assert.That(saved[0].Type, Is.EqualTo(SuppliedDocumentType.Other));
    }

    [Test]
    public async Task LegacyFile_ShowsTheConversionMessage_AndAddsNothing()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.ProjectName = "Contoso";
        viewModel.WorkspaceFolder = harness.CreateFolder("project");
        viewModel.CreateProject();

        var source = Path.Combine(harness.CreateFolder("docs"), "legacy.doc");
        await File.WriteAllTextAsync(source, "old");

        await viewModel.AddSuppliedFilesAsync(new[] { source });

        Assert.That(viewModel.SuppliedDocuments, Is.Empty);
        Assert.That(viewModel.SuppliedStatusText, Is.EqualTo("Old format. Save it as .docx and add it again."));
        Assert.That(viewModel.SuppliedCountText, Is.EqualTo("0 of 15 files"));
    }

    [Test]
    public async Task WithoutProject_FilesAreNotCopied_AndTheMessageSaysSo()
    {
        using var harness = new TestHarness();
        var source = Path.Combine(harness.CreateFolder("docs"), "spec.md");
        await File.WriteAllTextAsync(source, "spec");

        await harness.ViewModel.AddSuppliedFilesAsync(new[] { source });

        Assert.That(harness.ViewModel.SuppliedDocuments, Is.Empty);
        Assert.That(harness.ViewModel.SuppliedStatusText, Does.Contain("Create the project first"));
    }
}
