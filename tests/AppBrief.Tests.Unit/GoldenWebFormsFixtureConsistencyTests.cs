using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class GoldenWebFormsFixtureConsistencyTests
{
    private string _repoRoot = null!;
    private string _fixtureDir = null!;

    [OneTimeSetUp]
    public void Setup()
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var dir = new DirectoryInfo(testDir);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            {
                _repoRoot = dir.FullName;
                break;
            }
            dir = dir.Parent;
        }

        Assert.That(_repoRoot, Is.Not.Null, "Repository root must be discoverable.");
        _fixtureDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-webforms");
        Assert.That(Directory.Exists(_fixtureDir), Is.True, $"Fixture directory must exist at {_fixtureDir}");
    }

    [Test]
    public async Task FixtureManifest_ObjectCounts_MatchExpectedFacts()
    {
        var factsPath = Path.Combine(_fixtureDir, "expected-facts.json");
        Assert.That(File.Exists(factsPath), Is.True);

        var factsJson = await File.ReadAllTextAsync(factsPath);
        using var factsDoc = JsonDocument.Parse(factsJson);
        var root = factsDoc.RootElement;

        var projects = root.GetProperty("projects").EnumerateArray().ToList();
        var files = root.GetProperty("files").EnumerateArray().ToList();
        var types = root.GetProperty("types").EnumerateArray().ToList();
        var members = root.GetProperty("members").EnumerateArray().ToList();
        var configs = root.GetProperty("config_entries").EnumerateArray().ToList();
        var plantedSecrets = root.GetProperty("planted_secrets").EnumerateArray().ToList();
        var reflectionPatterns = root.GetProperty("reflection_patterns").EnumerateArray().ToList();
        var exclusions = root.GetProperty("exclusions").EnumerateArray().ToList();
        var markupFiles = root.GetProperty("markup_files").EnumerateArray().ToList();
        var markupDirectives = root.GetProperty("markup_directives").EnumerateArray().ToList();
        var markupControls = root.GetProperty("markup_controls").EnumerateArray().ToList();
        var markupEvents = root.GetProperty("markup_events").EnumerateArray().ToList();
        var markupDataBindings = root.GetProperty("markup_data_bindings").EnumerateArray().ToList();
        var markupExpressionBuilders = root.GetProperty("markup_expression_builders").EnumerateArray().ToList();
        var markupNavigationLinks = root.GetProperty("markup_navigation_links").EnumerateArray().ToList();
        var markupEdgeCases = root.GetProperty("markup_edge_cases").EnumerateArray().ToList();

        Assert.That(projects.Count, Is.EqualTo(4), "Must have exactly 4 projects.");
        Assert.That(files.Count, Is.EqualTo(67), "Must have 67 C# files (between 60 and 80).");
        Assert.That(types.Count, Is.EqualTo(54), "Must have 54 types.");
        Assert.That(members.Count, Is.EqualTo(102), "Must have 102 members.");
        Assert.That(configs.Count, Is.EqualTo(8), "Must have 8 configuration entries.");
        Assert.That(plantedSecrets.Count, Is.EqualTo(6), "Must have exactly 6 planted secrets.");
        Assert.That(reflectionPatterns.Count, Is.EqualTo(4), "Must have exactly 4 reflection patterns.");
        Assert.That(exclusions.Count, Is.GreaterThanOrEqualTo(10), "Must have exclusions configured.");

        // Markup oracle counts
        Assert.That(markupFiles.Count, Is.EqualTo(21), "Must have exactly 21 markup files (12 aspx, 1 master, 4 ascx, 2 ashx, 1 asmx, 1 asax).");
        Assert.That(markupDirectives.Count, Is.EqualTo(24), "Must have exactly 24 directives.");
        Assert.That(markupControls.Count, Is.EqualTo(97), "Must have 97 controls across pages/controls/master.");
        Assert.That(markupEvents.Count, Is.EqualTo(15), "Must have 15 event bindings.");
        Assert.That(markupEvents.Count(e => e.GetProperty("is_unresolved").GetBoolean()), Is.EqualTo(3), "Must have exactly 3 unresolved event handlers.");
        Assert.That(markupDataBindings.Count, Is.EqualTo(8), "Must have 8 data bindings.");
        Assert.That(markupExpressionBuilders.Count, Is.EqualTo(2), "Must have 2 expression builders.");
        Assert.That(markupNavigationLinks.Count, Is.EqualTo(17), "Must have 17 navigation links.");
        Assert.That(markupEdgeCases.Count, Is.EqualTo(6), "Must have 6 recorded edge cases.");
    }

    [Test]
    public async Task PlantedSecrets_ExistInFixtureFiles_ExactlyAsListed_AT_07()
    {
        var secretsPath = Path.Combine(_fixtureDir, "planted-secrets.json");
        Assert.That(File.Exists(secretsPath), Is.True);

        var secretsJson = await File.ReadAllTextAsync(secretsPath);
        using var secretsDoc = JsonDocument.Parse(secretsJson);

        foreach (var sec in secretsDoc.RootElement.EnumerateArray())
        {
            var relPath = sec.GetProperty("file").GetString()!;
            var secretVal = sec.GetProperty("secret_value").GetString()!;
            var line = sec.GetProperty("line").GetInt32();

            var fullPath = Path.Combine(_fixtureDir, relPath.Replace('/', Path.DirectorySeparatorChar));
            Assert.That(File.Exists(fullPath), Is.True, $"Planted secret file {relPath} must exist.");

            var fileLines = await File.ReadAllLinesAsync(fullPath);
            Assert.That(fileLines.Length, Is.GreaterThanOrEqualTo(line), $"File {relPath} line {line} out of range.");

            var targetLine = fileLines[line - 1];
            Assert.That(targetLine, Does.Contain(secretVal), $"Secret {secretVal} must exist on line {line} of {relPath}.");
        }
    }

    [Test]
    public async Task ExcludedFoldersAndFiles_ExistOnDisk_AndEveryOracleFileExists()
    {
        var factsPath = Path.Combine(_fixtureDir, "expected-facts.json");
        var factsJson = await File.ReadAllTextAsync(factsPath);
        using var factsDoc = JsonDocument.Parse(factsJson);
        var root = factsDoc.RootElement;

        // Check exclusions exist on disk
        foreach (var exc in root.GetProperty("exclusions").EnumerateArray())
        {
            var relPath = exc.GetProperty("path").GetString()!;
            var fullPath = Path.Combine(_fixtureDir, relPath.Replace('/', Path.DirectorySeparatorChar));
            var exists = Directory.Exists(fullPath) || File.Exists(fullPath);
            Assert.That(exists, Is.True, $"Excluded item {relPath} must exist on disk.");
        }

        // Check every file in oracle exists on disk
        foreach (var f in root.GetProperty("files").EnumerateArray())
        {
            var relPath = f.GetProperty("path").GetString()!;
            var fullPath = Path.Combine(_fixtureDir, relPath.Replace('/', Path.DirectorySeparatorChar));
            Assert.That(File.Exists(fullPath), Is.True, $"Oracle file {relPath} must exist on disk.");
        }
    }

    [Test]
    public async Task Generator_Is100PercentDeterministic_ByteIdentical()
    {
        var scriptPath = Path.Combine(_repoRoot, "tools", "generate-golden-webforms-fixture.py");
        Assert.That(File.Exists(scriptPath), Is.True);

        var tempDir = Path.Combine(Path.GetTempPath(), $"GoldenWebForms_Determinism_{Guid.NewGuid():N}");
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "python",
                Arguments = $"\"{scriptPath}\" \"{tempDir}\"",
                WorkingDirectory = _repoRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };

            using var proc = Process.Start(psi)!;
            var stdErr = await proc.StandardError.ReadToEndAsync();
            await proc.WaitForExitAsync();
            Assert.That(proc.ExitCode, Is.EqualTo(0), $"Generator failed: {stdErr}");

            // Compare byte-for-byte all files in tempDir vs _fixtureDir
            var origFiles = Directory.GetFiles(_fixtureDir, "*", SearchOption.AllDirectories)
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToList();

            foreach (var orig in origFiles)
            {
                var rel = Path.GetRelativePath(_fixtureDir, orig);
                var regenerated = Path.Combine(tempDir, rel);
                Assert.That(File.Exists(regenerated), Is.True, $"File {rel} was not regenerated.");

                var origBytes = await File.ReadAllBytesAsync(orig);
                var regenBytes = await File.ReadAllBytesAsync(regenerated);
                var origHash = Convert.ToHexStringLower(SHA256.HashData(origBytes));
                var regenHash = Convert.ToHexStringLower(SHA256.HashData(regenBytes));

                Assert.That(regenHash, Is.EqualTo(origHash), $"Byte-for-byte mismatch on file {rel}");
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, recursive: true); } catch (IOException) { }
            }
        }
    }
}
