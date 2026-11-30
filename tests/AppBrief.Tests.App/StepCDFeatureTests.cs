using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Facts;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class StepCDFeatureTests
{
    [Test]
    public async Task DocumentWorkspaceTools_InspectsSearchesAndLocksSections()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"appbrief_tools_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        var dbPath = Path.Combine(tempRoot, "facts.db");
        try
        {
            using var store = new SqliteFactStore(dbPath);
            await store.InitializeAsync(CancellationToken.None);
            var id = EntityIdGenerator.Compute(EntityType.Feature, "feat:SubmitOrder");
            await store.SaveFactAsync(new Fact(id, EntityType.Feature, "feat:SubmitOrder", "SubmitOrder", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("OrderController.cs", 42), "Roslyn", "1", "h1", "{}"));

            var inspected = await DocumentWorkspaceTools.InspectFactAsync(store, id);
            Assert.That(inspected, Is.Not.Null);
            Assert.That(inspected!.SourceLocation, Is.EqualTo("OrderController.cs:42"));

            var search = await DocumentWorkspaceTools.SearchFactsAsync(store, "Submit");
            Assert.That(search, Has.Count.EqualTo(1));

            var tools = new DocumentWorkspaceTools(tempRoot);
            await tools.LockSectionEditAsync("DOC-10", "1. Overview", "Locked custom narrative.");
            var locks = await tools.LoadLockedSectionsAsync();
            Assert.That(locks, Has.Count.EqualTo(1));
            Assert.That(locks[0].EditedText, Is.EqualTo("Locked custom narrative."));
        }
        finally
        {
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true); } catch (IOException) { }
        }
    }

    [Test]
    public void SettingsPageViewModel_TogglesDarkMode()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"appbrief_dm_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            using var inputs = new InputsViewModel(
                new AppBrief.Core.Workspace.WorkspaceService(),
                new NullFolderPicker(),
                new NullPreferencesStore(),
                new CodeInventoryService(),
                new AppBrief.Extractors.Database.Connection.SqlConnectionTester(),
                userProviderProfilesStore: new UserProviderProfilesStore(Path.Combine(tempRoot, "profiles")));
            var vm = new SettingsPageViewModel(inputs);
            Assert.That(vm.IsDarkMode, Is.False);
            vm.ToggleDarkModeCommand.Execute(null);
            Assert.That(vm.IsDarkMode, Is.True);
        }
        finally
        {
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true); } catch (IOException) { }
        }
    }

    private sealed class NullFolderPicker : IFolderPicker
    {
        public string? PickFolder(string title, string? initialPath = null) => null;
    }

    private sealed class NullPreferencesStore : IUserPreferencesStore
    {
        private UserPreferences _prefs = new(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        public string PreferencesPath => string.Empty;
        public UserPreferences Load() => _prefs;
        public void Save(UserPreferences preferences) => _prefs = preferences;
        public UserPreferences RememberWorkspace(string workspacePath) => _prefs;
        public UserPreferences RememberSourceFolder(string sourcePath) => _prefs;
        public UserPreferences RememberServer(string serverName) => _prefs;
        public UserPreferences SetMascotVisible(bool isVisible) => _prefs;
    }
}
