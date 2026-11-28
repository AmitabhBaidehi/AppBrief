using System.IO;
using AppBrief.Contracts.Security;
using AppBrief.App.Services;
using AppBrief.Extractors.Database.Connection;
using AppBrief.App.ViewModels;
using AppBrief.Core.Providers;
using AppBrief.Extractors.Code.Models;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public class InputsViewModelTests
{
    private static readonly int[] ExpectedStepNumbers = { 1, 2, 3, 4, 5 };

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
        Assert.That(viewModel.HasProject, Is.True);
        Assert.That(viewModel.AutoSaveText, Is.EqualTo("Saved automatically"));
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
    public async Task SelectedFiles_ProduceOneStatusRowPerSelectionAndKeepRepeatedSelections()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.ProjectName = "Contoso";
        viewModel.WorkspaceFolder = Path.Combine(harness.Root, "project");
        viewModel.CreateProject();
        var inputs = Path.Combine(harness.Root, "selected");
        Directory.CreateDirectory(inputs);
        var markdown = Path.Combine(inputs, "requirements.md");
        var sql = Path.Combine(inputs, "schema.sql");
        var svg = Path.Combine(inputs, "diagram.svg");
        await File.WriteAllTextAsync(markdown, "requirements");
        await File.WriteAllTextAsync(sql, "select 1");
        await File.WriteAllTextAsync(svg, "<svg />");

        await viewModel.AddSuppliedFilesAsync(new[] { markdown, sql, svg });
        await viewModel.AddSuppliedFilesAsync(new[] { markdown });

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.InputFiles.Count, Is.EqualTo(4));
            Assert.That(viewModel.InputFiles.All(row => !string.IsNullOrWhiteSpace(row.Asset.ContentHash)), Is.True);
            Assert.That(viewModel.InputFiles.Count(row => row.ParseStatus == "NotSupportedYet"), Is.EqualTo(1));
            Assert.That(viewModel.InputFiles.Count(row => row.ParseStatus == "Pending"), Is.EqualTo(3));
            Assert.That(viewModel.InputFiles.Single(row => row.Asset.FileName == "schema.sql").ParseStatus, Is.EqualTo("Pending"));
            Assert.That(viewModel.InputFiles[0].Asset.RelativePath, Does.Contain("inputs"));
            Assert.That(viewModel.InputFiles[^1].Message, Does.Contain("new version"));
        });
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
    public void DatabaseSelection_AllowsSwitchingBetweenDiscoveredDatabases()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.ProjectName = "MultiDbTest";
        viewModel.WorkspaceFolder = Path.Combine(harness.Root, "ws-multidb");
        viewModel.CreateProject();
        viewModel.Server = "localhost";
        viewModel.Databases.Add("SalesDb");
        viewModel.Databases.Add("ReportingDb");
        viewModel.SelectedDatabase = "SalesDb";

        Assert.That(viewModel.Databases, Has.Count.EqualTo(2));
        Assert.That(viewModel.SelectedDatabase, Is.EqualTo("SalesDb"));

        viewModel.SelectedDatabase = "ReportingDb";
        Assert.That(viewModel.SelectedDatabase, Is.EqualTo("ReportingDb"));
        viewModel.CreateProjectCommand.Execute(null);
        var json = File.ReadAllText(Path.Combine(viewModel.WorkspaceFolder, "appbrief.json"));
        Assert.That(json, Does.Contain("ReportingDb"));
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
        Assert.That(viewModel.ProjectsCount, Is.EqualTo(1));
        Assert.That(viewModel.FilesCount, Is.EqualTo(68));
        Assert.That(viewModel.LinesOfCode, Is.EqualTo(4410));
        Assert.That(viewModel.TargetFrameworks, Does.Contain("net472"));
        Assert.That(viewModel.HasScanResults, Is.True);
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

        Assert.That(plan.RunMessage, Does.Contain("Choose a project folder"));
    }

    [Test]
    public void Shell_Navigation_DisabledStepsCarryReasons()
    {
        using var harness = new TestHarness();
        var plan = new AnalysisPlanViewModel(harness.ViewModel);
        using var liveRun = new LiveRunViewModel(new FakeRunHost(), new RecordingDispatcher(), new FakeConfirmation());
        var shell = new MainShellViewModel(Core.Identity.ProductIdentity.Instance, harness.ViewModel, plan, liveRun);

        Assert.That(shell.NavItems.Count, Is.EqualTo(5));
        Assert.That(shell.NavItems.Select(item => item.Number), Is.EqualTo(ExpectedStepNumbers));
        Assert.That(shell.NavItems[0].IsEnabled, Is.True);
        Assert.That(shell.NavItems[1].IsEnabled, Is.True);
        Assert.That(shell.NavItems[2].IsEnabled, Is.False);
        Assert.That(shell.NavItems[2].Reason, Is.EqualTo("Available after a run starts"));
        Assert.That(shell.NavItems[3].IsEnabled, Is.True,
            "The document catalog must be visible before the first run so the full pack is known up front.");
        Assert.That(shell.NavItems[3].AccessibleName, Does.Contain("Documents"));
        Assert.That(shell.NavItems.Where(item => !item.IsEnabled).All(item => item.Reason!.Length < 70), Is.True,
            "Locked steps must show one short reason, never a paragraph.");
        Assert.That(shell.CurrentContent, Is.SameAs(harness.ViewModel));
    }

    [Test]
    public void SourceFolderChange_StartsTheScanWithoutAScanButton()
    {
        using var harness = new TestHarness();
        harness.ViewModel.SourceRoot = harness.CreateFolder("source");

        Assert.That(harness.ViewModel.HasScanResults, Is.True, "Choosing a folder must start the scan.");
        Assert.That(harness.ViewModel.ProjectsCount, Is.EqualTo(0));
        Assert.That(harness.ViewModel.IsScanning, Is.False);
    }

    [Test]
    public void AutoSave_WritesChangesWithoutASaveButton()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        viewModel.ProjectName = "First name";
        viewModel.WorkspaceFolder = Path.Combine(harness.Root, "project");
        viewModel.CreateProjectCommand.Execute(null);

        viewModel.ProjectName = "Second name";
        viewModel.FlushAutoSave();

        var projectFile = Path.Combine(viewModel.WorkspaceFolder, "appbrief.json");
        Assert.That(File.ReadAllText(projectFile), Does.Contain("Second name"), "Changes must be saved automatically.");
        Assert.That(viewModel.AutoSaveText, Is.EqualTo("Saved automatically"));
    }

    [Test]
    public void AutoSave_CoalescesRapidEdits_AndFlushesOnClose()
    {
        using var harness = new TestHarness();
        var clock = new TestTimeProvider();
        using var viewModel = new InputsViewModel(harness.Workspace, harness.Picker, harness.Preferences, harness.Inventory, new SqlConnectionTester(), clock);

        viewModel.ProjectName = "First name";
        viewModel.WorkspaceFolder = Path.Combine(harness.Root, "project");
        viewModel.CreateProjectCommand.Execute(null);

        var projectFile = Path.Combine(viewModel.WorkspaceFolder, "appbrief.json");

        viewModel.ProjectName = "N";
        viewModel.ProjectName = "Ne";
        viewModel.ProjectName = "New name";

        Assert.That(clock.TimersCreated, Is.GreaterThan(0), "Each edit must schedule a delayed save.");
        Assert.That(File.ReadAllText(projectFile), Does.Not.Contain("New name"), "Rapid edits must not write on every keystroke.");

        // Closing the app flushes whatever is pending.
        viewModel.FlushAutoSave();
        Assert.That(File.ReadAllText(projectFile), Does.Contain("New name"));
    }

    [Test]
    public void Continue_FlushesPendingChanges()
    {
        using var harness = new TestHarness();
        var clock = new TestTimeProvider();
        using var viewModel = new InputsViewModel(harness.Workspace, harness.Picker, harness.Preferences, harness.Inventory, new SqlConnectionTester(), clock);

        viewModel.ProjectName = "First name";
        viewModel.WorkspaceFolder = Path.Combine(harness.Root, "project");
        viewModel.CreateProjectCommand.Execute(null);
        viewModel.SourceRoot = harness.CreateFolder("source");
        viewModel.ProjectName = "Saved on navigation";

        viewModel.ContinueCommand.Execute(null);

        var projectFile = Path.Combine(viewModel.WorkspaceFolder, "appbrief.json");
        Assert.That(File.ReadAllText(projectFile), Does.Contain("Saved on navigation"));
    }

    [Test]
    public void SqlPasswordAuth_RestoresOnlyTheSecretBoundToTheCurrentProjectAndServer()
    {
        using var harness = new TestHarness();
        var projectRoot = Path.Combine(harness.Root, "project");
        var normalizedProjectRoot = Path.GetFullPath(projectRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var secrets = new FakeSecureSecretStore();
        secrets.Save($"sql/{normalizedProjectRoot}/SERVER-A", "synthetic-db-password");
        using var viewModel = new InputsViewModel(
            harness.Workspace,
            harness.Picker,
            harness.Preferences,
            harness.Inventory,
            new SqlConnectionTester(),
            secureSecretStore: secrets);

        viewModel.WorkspaceFolder = projectRoot;
        viewModel.Server = "server-a";
        viewModel.AuthMode = SqlAuthMode.SqlPassword;
        Assert.That(viewModel.Password, Is.EqualTo("synthetic-db-password"));

        viewModel.Server = "server-b";
        Assert.That(viewModel.Password, Is.Empty, "A password saved for another server must not carry over.");
    }

    [Test]
    public void Continue_IsDisabledWithoutAValidInput_AndRaisesTheEventWithOne()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;
        var raised = 0;
        viewModel.ContinueRequested += (_, _) => raised++;

        Assert.That(viewModel.ContinueCommand.CanExecute(null), Is.False);
        Assert.That(viewModel.FooterHint, Is.EqualTo("Add a source folder or a database to continue."));

        viewModel.SourceRoot = harness.CreateFolder("source");

        Assert.That(viewModel.ContinueCommand.CanExecute(null), Is.True);
        Assert.That(viewModel.FooterHint, Does.Contain("Ready"));
        viewModel.ContinueCommand.Execute(null);
        Assert.That(raised, Is.EqualTo(1));
    }

    [Test]
    public void RecentLists_AreHiddenUntilTheyHaveEntries()
    {
        using var harness = new TestHarness();
        var viewModel = harness.ViewModel;

        Assert.That(viewModel.HasRecentSourceFolders, Is.False);
        Assert.That(viewModel.HasRecentServers, Is.False);

        harness.Picker.Result = harness.CreateFolder("picked");
        viewModel.BrowseSourceFolderCommand.Execute(null);

        Assert.That(viewModel.HasRecentSourceFolders, Is.True);
        Assert.That(viewModel.HasRecentServers, Is.False);
    }

    [Test]
    public void Shell_ContinuesToThePlanWhenTheInputsScreenAsks()
    {
        using var harness = new TestHarness();
        harness.ViewModel.SourceRoot = harness.CreateFolder("source");
        var plan = new AnalysisPlanViewModel(harness.ViewModel);
        using var liveRun = new LiveRunViewModel(new FakeRunHost(), new RecordingDispatcher(), new FakeConfirmation());
        var shell = new MainShellViewModel(Core.Identity.ProductIdentity.Instance, harness.ViewModel, plan, liveRun);

        harness.ViewModel.ContinueCommand.Execute(null);

        Assert.That(shell.SelectedItem?.Screen, Is.EqualTo(AppScreen.AnalysisPlan));
        Assert.That(shell.CurrentContent, Is.SameAs(plan));
    }

    private sealed class FakeSecureSecretStore : ISecureSecretStore
    {
        private readonly Dictionary<string, string> _secrets = new(StringComparer.Ordinal);

        public void Save(string key, string secret) => _secrets[key] = secret;

        public bool TryGet(string key, out string? secret) => _secrets.TryGetValue(key, out secret);

        public void Remove(string key) => _secrets.Remove(key);
    }
}
