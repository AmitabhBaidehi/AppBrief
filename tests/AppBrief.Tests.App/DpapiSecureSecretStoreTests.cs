using System.Text;
using System.IO;
using AppBrief.Core.Identity;
using AppBrief.Security.Credentials;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class DpapiSecureSecretStoreTests
{
    private string _root = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "AppBrief_DpapiSecrets_" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Test]
    public void Save_EncryptsForCurrentUserAndRoundTrips()
    {
        var store = new DpapiSecureSecretStore(ProductIdentity.Instance, _root);
        const string secret = "synthetic-sql-password-83c1d5";

        store.Save("project-a/server-a", secret);

        Assert.That(store.TryGet("project-a/server-a", out var loaded), Is.True);
        Assert.That(loaded, Is.EqualTo(secret));
        Assert.That(store.TryGet("project-b/server-a", out _), Is.False);

        foreach (var path in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
        {
            var contents = File.ReadAllBytes(path);
            Assert.That(Encoding.UTF8.GetString(contents), Does.Not.Contain(secret), $"Secret appeared in {Path.GetFileName(path)}");
        }
    }

    [Test]
    public void Remove_DeletesOnlyTheRequestedCredential()
    {
        var store = new DpapiSecureSecretStore(ProductIdentity.Instance, _root);
        store.Save("project-a/server-a", "synthetic-a-17e9");
        store.Save("project-a/server-b", "synthetic-b-bb04");

        store.Remove("project-a/server-a");

        Assert.That(store.TryGet("project-a/server-a", out _), Is.False);
        Assert.That(store.TryGet("project-a/server-b", out var value), Is.True);
        Assert.That(value, Is.EqualTo("synthetic-b-bb04"));
    }
}
