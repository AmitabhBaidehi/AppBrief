using System.IO;
using AppBrief.App.ViewModels;
using AppBrief.Extractors.Code.Models;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public class InputsViewModelTests
{
    private static readonly int[] ExpectedStepNumbers = { 1, 2, 3, 4 };

    private static readonly SourceInventory SampleInventory = new(
        new[] { "Shop.sln" },
        new[]
        {
            new DiscoveredProject("Shop.Web", "Shop.Web/Shop.Web.csproj", "old", new[] { "net472" }, Array.Empty<string>(), Array.Empty<DiscoveredPackageRef>(), Array.Empty<DiscoveredAssemblyRef>())
        },
        Array.Empty<DiscoveredFile>(),
        Array.Empty<DiscoveredExclusion>(),
        68,
        4410);

    [Test]
    public void CreateProject_WritesProjectFileWithoutCredentials()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.ProjectName = "Contoso Portal";
        viewModel.ClientLabel = "Contoso";
        viewModel.WorkspaceFolder = Path.Combine(harness.Root, "workspace");
        viewModel.Server = "sql01";
        viewModel.AuthMode = Extractors.Database.Connection.SqlAuthMode.SqlPassword;
        viewModel.UserName = "reader";
        viewModel.Password = "SuperSecret!42";

        viewModel.CreateProjectCommand.Execute(null);

        var projectFile = Path.Combine(viewModel.WorkspaceFolder, "appbrief.json");
        Assert.That(File.Exists(projectFile), Is.True, "The workspace project file must be created.");
        var text = File.ReadAllText(projectFile);
        Assert.That(text, Does.Contain("Contoso Portal"));
        Assert.That(text, Does.Not.Contain("SuperSecret!42"), "Passwords must never be written to the project file.");
        Assert.That(text, Does.Not.Contain("reader"), "SQL user names must never be written to the project file.");
        Assert.That(viewModel.ProjectStatusText, Does.StartWith("✔"));
    }

    [Test]
    public void Validation_MissingProjectAndResultsFolder_ReportsFixWithErrorMessage()
    {
        using var harness = new TestHarness();

        var issues = harness.ViewModel.Issues;

        Assert.That(issues.Any(issue => issue.Message.Contains("project name", StringComparison.OrdinalIgnoreCase) && issue.Fix.Length > 0), Is.True);
        Assert.That(issues.Any(issue => issue.Message.Contains("results folder", StringComparison.OrdinalIgnoreCase) && issue.Fix.Length > 0), Is.True);
        Assert.That(issues[0].Display, Does.StartWith("✖"), "Status must be labelled, never colour alone.");
        Assert.That(harness.ViewModel.HasErrors, Is.True);
        Assert.That(harness.ViewModel.CanRun, Is.False);
    }

    [Test]
    public void Validation_MissingSourceFolder_ReportsFix()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.SourceRoot = Path.Combine(harness.Root, "does-not-exist");

        Assert.That(viewModel.Issues.Any(issue => issue.Message.Contains("source folder", StringComparison.OrdinalIgnoreCase)), Is.True);
        Assert.That(viewModel.HasValidCodeInput, Is.False);
        Assert.That(viewModel.CanRun, Is.False);
    }

    [Test]
    public void SqlAuthentication_WithoutPassword_ReportsFixAndWindowsDoesNot()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.Server = "sql01";
        viewModel.AuthMode = Extractors.Database.Connection.SqlAuthMode.SqlPassword;
        viewModel.UserName = "reader";

        Assert.That(viewModel.Issues.Any(issue => issue.Message.Contains("needs a password", StringComparison.OrdinalIgnoreCase)), Is.True);

        viewModel.IsWindowsAuth = true;

        Assert.That(viewModel.AuthMode, Is.EqualTo(Extractors.Database.Connection.SqlAuthMode.Windows));
        Assert.That(viewModel.Issues.Any(issue => issue.Message.Contains("needs a password", StringComparison.OrdinalIgnoreCase)), Is.False);
        Assert.That(viewModel.IsSqlAuth, Is.False);
    }

    [Test]
    public void RecentSourceFolders_DeduplicatesAndPersistsAcrossSessions()
    {
        using var harness = new TestHarness();
        var first = harness.CreateFolder("code-a");
        var second = harness.CreateFolder("code-b");

        harness.Picker.Result = first;
        harness.ViewModel.BrowseSourceFolderCommand.Execute(null);
        harness.Picker.Result = second;
        harness.ViewModel.BrowseSourceFolderCommand.Execute(null);

        using var reloaded = new InputsViewModel(
            harness.Workspace,
            harness.Picker,
            harness.Preferences,
            harness.Inventory,
            new Extractors.Database.Connection.SqlConnectionTester());

        Assert.That(reloaded.RecentSourceFolders, Does.Contain(first));
        Assert.That(reloaded.RecentSourceFolders, Does.Contain(second));
        Assert.That(reloaded.RecentSourceFolders.Count, Is.EqualTo(harness.ViewModel.RecentSourceFolders.Count));
    }

    [Test]
    public async Task Scan_ShowsProjectsFilesLinesAndFrameworks()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.SourceRoot = harness.CreateFolder("source");
        harness.Inventory.Result = SampleInventory;

        await viewModel.ScanSourceAsync();

        Assert.That(viewModel.ScanStatusText, Does.StartWith("✔"));
        Assert.That(viewModel.SourceCountsText, Does.Contain("1 projects"));
        Assert.That(viewModel.SourceCountsText, Does.Contain("68 files"));
        Assert.That(viewModel.SourceCountsText, Does.Contain("4,410"));
        Assert.That(viewModel.SourceCountsText, Does.Contain("net472"));
        Assert.That(viewModel.IsScanning, Is.False);
    }

    [Test]
    public async Task Scan_PermissionDenied_ReportsFix()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.SourceRoot = harness.CreateFolder("source");
        harness.Inventory.Failure = new UnauthorizedAccessException("denied");

        await viewModel.ScanSourceAsync();

        Assert.That(viewModel.ScanStatusText, Does.StartWith("✖"));
        Assert.That(viewModel.ScanStatusText, Does.Contain("What to do"));
    }

    [Test]
    public void Plan_RunIsDisabledWithoutInputsAndEnabledWithCodeOnly()
    {
        using var harness = new TestHarness();
        var plan = new AnalysisPlanViewModel(harness.ViewModel);

        Assert.That(plan.CanRun, Is.False);
        Assert.That(plan.RunCommand.CanExecute(null), Is.False);

        harness.ViewModel.SourceRoot = harness.CreateFolder("source");

        Assert.That(plan.CanRun, Is.True);
        Assert.That(plan.RunCommand.CanExecute(null), Is.True);
        Assert.That(plan.Summary, Does.Contain("code only"));
        Assert.That(plan.Stages.Single(stage => stage.Name == "Source inventory").IsAvailable, Is.True);
        var databaseStage = plan.Stages.Single(stage => stage.Name == "Database inventory");
        Assert.That(databaseStage.IsAvailable, Is.False);
        Assert.That(databaseStage.Reason, Does.Contain("Inputs screen"));
    }

    [Test]
    public void Plan_RunCommandExplainsThatRunningIsNotAvailableYet()
    {
        using var harness = new TestHarness();
        harness.ViewModel.SourceRoot = harness.CreateFolder("source");
        var plan = new AnalysisPlanViewModel(harness.ViewModel);

        plan.RunCommand.Execute(null);

        Assert.That(plan.RunMessage, Does.Contain("not available in this version"));
    }

    [Test]
    public void Shell_Navigation_DisabledStepsCarryReasons()
    {
        using var harness = new TestHarness();
        var plan = new AnalysisPlanViewModel(harness.ViewModel);
        var shell = new MainShellViewModel(Core.Identity.ProductIdentity.Instance, harness.ViewModel, plan);

        Assert.That(shell.NavItems.Count, Is.EqualTo(4));
        Assert.That(shell.NavItems.Select(item => item.Number), Is.EqualTo(ExpectedStepNumbers));
        Assert.That(shell.NavItems[0].IsEnabled, Is.True);
        Assert.That(shell.NavItems[1].IsEnabled, Is.True);
        Assert.That(shell.NavItems[2].IsEnabled, Is.False);
        Assert.That(shell.NavItems[2].Reason, Is.EqualTo("Available after a run starts"));
        Assert.That(shell.NavItems[3].IsEnabled, Is.False);
        Assert.That(shell.NavItems[3].Reason, Is.EqualTo("Available after the first run"));
        Assert.That(shell.NavItems[3].AccessibleName, Does.Contain("Unavailable"));
        Assert.That(shell.NavItems.Where(item => !item.IsEnabled).All(item => item.Reason!.Length < 70), Is.True,
            "Locked steps must show one short reason, never a paragraph.");
        Assert.That(shell.CurrentContent, Is.SameAs(harness.ViewModel));
    }
}
