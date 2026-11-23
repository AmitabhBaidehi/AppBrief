using System.IO;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class AppCodeHygieneTests
{
    [Test]
    public void AppCode_DoesNotBlockTheUiThread()
    {
        var root = FindRepositoryRoot();
        var appRoot = Path.Combine(root, "src", "AppBrief.App");
        var offenders = new List<string>();

        foreach (var file in Directory.EnumerateFiles(appRoot, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains(Path.Combine("obj"), StringComparison.Ordinal) || file.Contains(Path.Combine("bin"), StringComparison.Ordinal))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            foreach (var token in new[] { ".Result", ".Wait(", "Thread.Sleep" })
            {
                if (text.Contains(token, StringComparison.Ordinal))
                {
                    offenders.Add(Path.GetFileName(file) + ": " + token);
                }
            }
        }

        Assert.That(offenders, Is.Empty, string.Join(Environment.NewLine, offenders));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Directory.Build.props")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root was not found.");
    }
}
