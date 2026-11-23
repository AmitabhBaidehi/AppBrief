using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class GoldenFixturesConsistencyTests
{
    private string _repoRoot = null!;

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
    }

    [Test]
    public async Task GoldenMvcCore_ManifestAndSecrets_Consistent_And_ByteIdentical()
    {
        var fixtureDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-mvc-core");
        Assert.That(Directory.Exists(fixtureDir), Is.True);

        var factsPath = Path.Combine(fixtureDir, "expected-facts.json");
        Assert.That(File.Exists(factsPath), Is.True);
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(factsPath));
        var root = doc.RootElement;

        var controllers = root.GetProperty("controllers").EnumerateArray().ToList();
        var actions = root.GetProperty("actions").EnumerateArray().ToList();
        var areas = root.GetProperty("areas").EnumerateArray().ToList();
        var razorPages = root.GetProperty("razor_pages").EnumerateArray().ToList();
        var razorViews = root.GetProperty("razor_views").EnumerateArray().ToList();
        var di = root.GetProperty("di_registrations").EnumerateArray().ToList();
        var middleware = root.GetProperty("pipeline_middlewares").EnumerateArray().ToList();
        var viewLinks = root.GetProperty("view_links").EnumerateArray().ToList();
        var filters = root.GetProperty("filters").EnumerateArray().ToList();

        Assert.That(controllers.Count, Is.EqualTo(11));
        Assert.That(actions.Count, Is.EqualTo(23));
        Assert.That(areas.Count, Is.EqualTo(2));
        Assert.That(razorPages.Count, Is.EqualTo(1));
        Assert.That(razorViews.Count, Is.EqualTo(2));
        Assert.That(di.Count, Is.EqualTo(6));
        Assert.That(middleware.Count, Is.EqualTo(6));
        Assert.That(viewLinks.Count, Is.EqualTo(2));
        Assert.That(filters.Count, Is.EqualTo(1));

        // Check secrets
        var secretsPath = Path.Combine(fixtureDir, "planted-secrets.json");
        Assert.That(File.Exists(secretsPath), Is.True);
        using var secDoc = JsonDocument.Parse(await File.ReadAllTextAsync(secretsPath));
        foreach (var sec in secDoc.RootElement.EnumerateArray())
        {
            var rel = sec.GetProperty("file").GetString()!;
            var raw = sec.GetProperty("raw_value").GetString()!;
            var line = sec.GetProperty("line").GetInt32();
            var fullPath = Path.Combine(fixtureDir, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.That(File.Exists(fullPath), Is.True, $"Secret file {rel} must exist.");
            var lines = await File.ReadAllLinesAsync(fullPath);
            Assert.That(lines.Length, Is.GreaterThanOrEqualTo(line));
            Assert.That(lines[line - 1], Does.Contain(raw));
        }

        // Test deterministic regeneration
        await VerifyDeterministicRegeneration("generate-golden-mvc-core.py", fixtureDir);
    }

    [Test]
    public async Task GoldenServices_ManifestAndSecrets_Consistent_And_ByteIdentical()
    {
        var fixtureDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-services");
        Assert.That(Directory.Exists(fixtureDir), Is.True);

        var factsPath = Path.Combine(fixtureDir, "expected-facts.json");
        Assert.That(File.Exists(factsPath), Is.True);
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(factsPath));
        var root = doc.RootElement;

        var contracts = root.GetProperty("service_contracts").EnumerateArray().ToList();
        var operations = root.GetProperty("operations").EnumerateArray().ToList();
        var dataContracts = root.GetProperty("data_contracts").EnumerateArray().ToList();
        var endpoints = root.GetProperty("config_endpoints").EnumerateArray().ToList();
        var unresolved = root.GetProperty("unresolved_endpoints").EnumerateArray().ToList();
        var webApiControllers = root.GetProperty("web_api_controllers").EnumerateArray().ToList();
        var webApiActions = root.GetProperty("web_api_actions").EnumerateArray().ToList();

        Assert.That(contracts.Count, Is.EqualTo(4));
        Assert.That(operations.Count, Is.EqualTo(14));
        Assert.That(dataContracts.Count, Is.EqualTo(4));
        Assert.That(endpoints.Count, Is.EqualTo(5));
        Assert.That(unresolved.Count, Is.EqualTo(1));
        Assert.That(webApiControllers.Count, Is.EqualTo(3));
        Assert.That(webApiActions.Count, Is.EqualTo(8));

        // Secrets
        var secretsPath = Path.Combine(fixtureDir, "planted-secrets.json");
        Assert.That(File.Exists(secretsPath), Is.True);
        using var secDoc = JsonDocument.Parse(await File.ReadAllTextAsync(secretsPath));
        foreach (var sec in secDoc.RootElement.EnumerateArray())
        {
            var rel = sec.GetProperty("file").GetString()!;
            var raw = sec.GetProperty("raw_value").GetString()!;
            var line = sec.GetProperty("line").GetInt32();
            var fullPath = Path.Combine(fixtureDir, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.That(File.Exists(fullPath), Is.True, $"Secret file {rel} must exist.");
            var lines = await File.ReadAllLinesAsync(fullPath);
            Assert.That(lines.Length, Is.GreaterThanOrEqualTo(line));
            Assert.That(lines[line - 1], Does.Contain(raw));
        }

        // Test deterministic regeneration
        await VerifyDeterministicRegeneration("generate-golden-services.py", fixtureDir);
    }

    [Test]
    public async Task GoldenSharePoint2016_ManifestAndSecrets_Consistent_And_ByteIdentical()
    {
        var fixtureDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-sharepoint2016");
        Assert.That(Directory.Exists(fixtureDir), Is.True);

        var factsPath = Path.Combine(fixtureDir, "expected-facts.json");
        Assert.That(File.Exists(factsPath), Is.True);
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(factsPath));
        var root = doc.RootElement;

        var package = root.GetProperty("package");
        var features = root.GetProperty("features").EnumerateArray().ToList();
        var fields = root.GetProperty("fields").EnumerateArray().ToList();
        var contentTypes = root.GetProperty("content_types").EnumerateArray().ToList();
        var listTemplates = root.GetProperty("list_templates").EnumerateArray().ToList();
        var listInstances = root.GetProperty("list_instances").EnumerateArray().ToList();
        var customActions = root.GetProperty("custom_actions").EnumerateArray().ToList();
        var receivers = root.GetProperty("receivers").EnumerateArray().ToList();
        var timerJobs = root.GetProperty("timer_jobs").EnumerateArray().ToList();
        var webParts = root.GetProperty("web_parts").EnumerateArray().ToList();

        Assert.That(package.GetProperty("name").GetString(), Is.EqualTo("CorporatePortal.SharePoint"));
        Assert.That(features.Count, Is.EqualTo(3));
        Assert.That(fields.Count, Is.EqualTo(2));
        Assert.That(contentTypes.Count, Is.EqualTo(1));
        Assert.That(listTemplates.Count, Is.EqualTo(1));
        Assert.That(listInstances.Count, Is.EqualTo(1));
        Assert.That(customActions.Count, Is.EqualTo(2));
        Assert.That(receivers.Count, Is.EqualTo(2));
        Assert.That(timerJobs.Count, Is.EqualTo(1));
        Assert.That(webParts.Count, Is.EqualTo(1));

        // Secrets
        var secretsPath = Path.Combine(fixtureDir, "planted-secrets.json");
        Assert.That(File.Exists(secretsPath), Is.True);
        using var secDoc = JsonDocument.Parse(await File.ReadAllTextAsync(secretsPath));
        foreach (var sec in secDoc.RootElement.EnumerateArray())
        {
            var rel = sec.GetProperty("file").GetString()!;
            var raw = sec.GetProperty("raw_value").GetString()!;
            var line = sec.GetProperty("line").GetInt32();
            var fullPath = Path.Combine(fixtureDir, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.That(File.Exists(fullPath), Is.True, $"Secret file {rel} must exist.");
            var lines = await File.ReadAllLinesAsync(fullPath);
            Assert.That(lines.Length, Is.GreaterThanOrEqualTo(line));
            Assert.That(lines[line - 1], Does.Contain(raw));
        }

        // Test deterministic regeneration
        await VerifyDeterministicRegeneration("generate-golden-sharepoint2016.py", fixtureDir);
    }

    private async Task VerifyDeterministicRegeneration(string scriptName, string expectedFixtureDir)
    {
        var scriptPath = Path.Combine(_repoRoot, "tools", scriptName);
        Assert.That(File.Exists(scriptPath), Is.True, $"Script {scriptName} must exist.");

        var tempDir = Path.Combine(Path.GetTempPath(), $"FixtureDeterminism_{Guid.NewGuid():N}");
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
            Assert.That(proc.ExitCode, Is.EqualTo(0), $"Generator {scriptName} failed: {stdErr}");

            var origFiles = Directory.GetFiles(expectedFixtureDir, "*", SearchOption.AllDirectories)
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToList();

            foreach (var orig in origFiles)
            {
                var rel = Path.GetRelativePath(expectedFixtureDir, orig);
                var regenerated = Path.Combine(tempDir, rel);
                Assert.That(File.Exists(regenerated), Is.True, $"File {rel} was not regenerated by {scriptName}.");

                var origBytes = await File.ReadAllBytesAsync(orig);
                var regenBytes = await File.ReadAllBytesAsync(regenerated);
                var origHash = Convert.ToHexStringLower(SHA256.HashData(origBytes));
                var regenHash = Convert.ToHexStringLower(SHA256.HashData(regenBytes));

                Assert.That(regenHash, Is.EqualTo(origHash), $"Byte-for-byte mismatch on file {rel} regenerated by {scriptName}");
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
