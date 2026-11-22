using System.Text.RegularExpressions;
using NUnit.Framework;

namespace AppBrief.Tests.Architecture;

[TestFixture]
public class CentralizedBrandingTests
{
    private const string BrandLiteral = "AppBrief";

    [Test]
    public void BrandLiteral_DoesNotAppearInSourceFilesOutsideAllowedLocations()
    {
        // Locate repository root from test binary directory
        var currentDir = TestContext.CurrentContext.TestDirectory;
        var repoRoot = FindRepoRoot(currentDir);

        Assert.That(repoRoot, Is.Not.Null, "Repository root must be discoverable.");

        var srcDir = Path.Combine(repoRoot!, "src");
        Assert.That(Directory.Exists(srcDir), Is.True, "src directory must exist.");

        var sourceFiles = Directory.GetFiles(srcDir, "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(srcDir, "*.xaml", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) &&
                        !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var violations = new List<string>();

        // Allow-list rules:
        // 1. ProductIdentity.cs (the single canonical source of truth)
        // 2. Lines that are namespace or using declarations
        // 3. XML documentation comments (/// ...) or regular comments (// ...)
        foreach (var file in sourceFiles)
        {
            var relativePath = Path.GetRelativePath(repoRoot!, file);

            // Allow ProductIdentity.cs to declare the brand literal
            if (relativePath.EndsWith("ProductIdentity.cs", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var trimmed = line.Trim();

                // Skip comments and XML docs
                if (trimmed.StartsWith("//", StringComparison.Ordinal) ||
                    trimmed.StartsWith("/*", StringComparison.Ordinal) ||
                    trimmed.StartsWith('*'))
                {
                    continue;
                }

                // Strip namespace, using declarations, and assembly attributes
                if (trimmed.StartsWith("namespace ", StringComparison.Ordinal) ||
                    trimmed.StartsWith("using ", StringComparison.Ordinal) ||
                    trimmed.StartsWith("[assembly:", StringComparison.Ordinal))
                {
                    continue;
                }

                // In XAML, skip x:Class declarations and xmlns namespace imports
                if (relativePath.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
                {
                    if (trimmed.Contains("x:Class=\"AppBrief.", StringComparison.Ordinal) ||
                        trimmed.Contains("xmlns:local=\"clr-namespace:AppBrief", StringComparison.Ordinal))
                    {
                        continue;
                    }
                }

                // Check for string literal occurrences: "AppBrief"
                if (Regex.IsMatch(line, "\"AppBrief\""))
                {
                    violations.Add($"{relativePath} (Line {i + 1}): {trimmed}");
                }
            }
        }

        Assert.That(violations, Is.Empty,
            $"Found hard-coded \"{BrandLiteral}\" literals outside allowed identity files:\n" +
            string.Join("\n", violations));
    }

    private static string? FindRepoRoot(string startDir)
    {
        var dir = new DirectoryInfo(startDir);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        return null;
    }
}
