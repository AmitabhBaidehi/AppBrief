using System.IO;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class MascotWidgetTests
{
    [Test]
    public void MascotCharacterView_UsesVectorGeometry_WithNoExternalRasterAssets()
    {
        var repoRoot = FindRepoRoot();
        var xamlPath = Path.Combine(repoRoot, "src", "AppBrief.App", "Views", "MascotCharacterView.xaml");
        var xaml = File.ReadAllText(xamlPath);

        Assert.That(xaml, Does.Contain("<Path"));
        Assert.That(xaml, Does.Contain("<Ellipse"));
        Assert.That(xaml, Does.Contain("<Canvas"));
        Assert.That(xaml, Does.Not.Contain("<Image"));
        Assert.That(xaml, Does.Not.Contain(".gif"));
        Assert.That(xaml, Does.Not.Contain(".lottie"));
        Assert.That(xaml, Does.Not.Contain(".riv"));
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "AppBrief.slnx")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("AppBrief.slnx not found.");
    }
}
