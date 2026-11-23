using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public class CopyRulesTests
{
    private static readonly string[] BannedPhrases =
    {
        "milestone",
        "phase ",
        "phase.",
        "not built",
        "next step",
        "coming soon",
        "todo",
        "arrives in",
        "workspace"
    };

    private static readonly Regex AttributeValuePattern = new("=\"([^\"]*)\"", RegexOptions.Compiled, TimeSpan.FromSeconds(5));
    private static readonly Regex StringLiteralPattern = new("\"([^\"\\\\\\r\\n]*)\"", RegexOptions.Compiled, TimeSpan.FromSeconds(5));
    private static readonly Regex IdentifierLiteralPattern = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled, TimeSpan.FromSeconds(5));

    [Test]
    public void VisibleCopy_ContainsNoInternalPlanningLanguage()
    {
        var appDirectory = Path.Combine(FindRepositoryRoot(), "src", "AppBrief.App");
        Assert.That(Directory.Exists(appDirectory), Is.True, "The application folder must exist.");

        var violations = new List<string>();

        foreach (var file in Directory.GetFiles(appDirectory, "*.xaml", SearchOption.AllDirectories))
        {
            if (IsBuildOutput(file))
            {
                continue;
            }

            foreach (Match match in AttributeValuePattern.Matches(File.ReadAllText(file)))
            {
                Check(file, match.Groups[1].Value, violations);
            }
        }

        foreach (var file in Directory.GetFiles(appDirectory, "*.cs", SearchOption.AllDirectories))
        {
            if (IsBuildOutput(file))
            {
                continue;
            }

            foreach (Match match in StringLiteralPattern.Matches(File.ReadAllText(file)))
            {
                if (IdentifierLiteralPattern.IsMatch(match.Groups[1].Value))
                {
                    continue;
                }

                Check(file, match.Groups[1].Value, violations);
            }
        }

        Assert.That(violations, Is.Empty,
            "User-visible copy must avoid internal planning language:\n" + string.Join("\n", violations));
    }

    private static void Check(string file, string value, List<string> violations)
    {
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith('{') || value.Contains("pack://", StringComparison.Ordinal))
        {
            return;
        }

        foreach (var phrase in BannedPhrases)
        {
            if (value.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                violations.Add($"{Path.GetFileName(file)}: \"{value}\" contains \"{phrase}\"");
            }
        }
    }

    private static bool IsBuildOutput(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) ||
        path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);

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

        throw new DirectoryNotFoundException("Repository root not found from the test directory.");
    }
}
