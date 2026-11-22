using System.Text.Json;
using NUnit.Framework;

namespace AppBrief.Tests.Golden;

[TestFixture]
public class GeneratedReportConsistencyTests
{
    [Test]
    public void GeneratedReport_DoesNotContainFalsePositiveZeroErrorClaims()
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var repoRoot = FindRepoRoot(testDir) ?? throw new InvalidOperationException("Repo root not found.");
        var m1eDir = Path.Combine(repoRoot, "docs", "spikes", "m1e");

        var matrixJsonPath = Path.Combine(m1eDir, "matrix.json");
        Assert.That(File.Exists(matrixJsonPath), Is.True, "matrix.json must exist.");

        var json = File.ReadAllText(matrixJsonPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var milestoneStatus = root.GetProperty("milestoneStatus").GetString();
        var fixtures = root.GetProperty("fixtures");

        foreach (var f in fixtures.EnumerateArray())
        {
            var fKey = f.GetProperty("fixtureKey").GetString()!;
            var htmlPage = f.GetProperty("htmlPageName").GetString()!;
            var htmlPath = Path.Combine(m1eDir, htmlPage);
            Assert.That(File.Exists(htmlPath), Is.True, $"HTML file {htmlPage} must exist.");

            var htmlContent = File.ReadAllText(htmlPath);

            var bestStrat = f.GetProperty("bestStrategyName").GetString()!;
            foreach (var s in f.GetProperty("strategies").EnumerateArray())
            {
                var sName = s.GetProperty("strategyName").GetString()!;
                if (sName != bestStrat) continue;

                int computedFailures = s.GetProperty("computedFailures").GetInt32();
                if (computedFailures > 0)
                {
                    Assert.That(htmlContent, Does.Not.Contain("0 errors"), $"{htmlPage} must not claim '0 errors' when computed failures are > 0");
                    Assert.That(htmlContent, Does.Not.Contain("zero errors"), $"{htmlPage} must not claim 'zero errors' when computed failures are > 0");
                    Assert.That(htmlContent, Does.Not.Contain("ZERO FAILURES"), $"{htmlPage} must not claim 'ZERO FAILURES' when computed failures are > 0");
                    Assert.That(htmlContent, Does.Not.Contain("Ready for product owner review"), $"{htmlPage} must not claim 'Ready for product owner review' when failures exist");
                }
            }
        }

        var indexHtmlPath = Path.Combine(m1eDir, "index.html");
        var indexContent = File.ReadAllText(indexHtmlPath);
        if (milestoneStatus == "Not ready")
        {
            Assert.That(indexContent, Does.Not.Contain("Ready for product owner review"));
            Assert.That(indexContent, Does.Contain("Not ready"));
        }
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
