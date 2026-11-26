using System.IO;
using AppBrief.App.Services;
using AppBrief.Core.Identity;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class MascotVisibilityPreferenceTests
{
    [Test]
    public void VisibilityPreferencePersistsAndOlderFilesDefaultToVisible()
    {
        var root = Path.Combine(Path.GetTempPath(), "appbrief-mascot-prefs-" + Guid.NewGuid().ToString("N"));
        var store = new JsonUserPreferencesStore(root, ProductIdentity.Instance);
        Directory.CreateDirectory(root);

        try
        {
            File.WriteAllText(store.PreferencesPath,
                "{\"RecentWorkspaces\":[],\"RecentSourceFolders\":[],\"RecentServers\":[]}");
            Assert.That(store.Load().MascotVisible, Is.True, "Older preferences must keep the mascot visible by default.");

            using var mascot = new MascotService(preferences: store);
            Assert.That(mascot.IsVisible, Is.True);
            mascot.IsVisible = false;
            var reopened = new JsonUserPreferencesStore(root, ProductIdentity.Instance);
            Assert.That(reopened.Load().MascotVisible, Is.False);

            using var restoredMascot = new MascotService(preferences: reopened);
            Assert.That(restoredMascot.IsVisible, Is.False);
            restoredMascot.IsVisible = true;
            Assert.That(store.Load().MascotVisible, Is.True);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
