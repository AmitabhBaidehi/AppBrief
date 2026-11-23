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
        Assert.That(middleware.Count, Is.EqualTo(8));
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

    [Test]
    public async Task GoldenFixtures_OracleFileLineGuard_SymbolsMatchSource()
    {
        // 1. golden-services
        var srvDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-services");
        using var srvDoc = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(srvDir, "expected-facts.json")));
        var srvRoot = srvDoc.RootElement;

        var srvContracts = srvRoot.GetProperty("service_contracts").EnumerateArray().ToDictionary(
            c => c.GetProperty("name").GetString()!,
            c => (Path: c.GetProperty("relative_path").GetString()!, Line: c.GetProperty("line").GetInt32()));

        foreach (var (name, loc) in srvContracts)
        {
            await AssertSourceContainsSymbolAsync(srvDir, loc.Path, loc.Line, name);
        }

        foreach (var op in srvRoot.GetProperty("operations").EnumerateArray())
        {
            var svcName = op.GetProperty("service").GetString()!;
            var opName = op.GetProperty("name").GetString()!;
            var line = op.GetProperty("line").GetInt32();
            var relPath = srvContracts[svcName].Path;
            await AssertSourceContainsSymbolAsync(srvDir, relPath, line, opName);
        }

        foreach (var dc in srvRoot.GetProperty("data_contracts").EnumerateArray())
        {
            var name = dc.GetProperty("name").GetString()!;
            var relPath = dc.GetProperty("relative_path").GetString()!;
            var line = dc.GetProperty("line").GetInt32();
            await AssertSourceContainsSymbolAsync(srvDir, relPath, line, name);
        }

        var webApiCtrls = srvRoot.GetProperty("web_api_controllers").EnumerateArray().ToDictionary(
            c => c.GetProperty("name").GetString()!,
            c => (Path: c.GetProperty("relative_path").GetString()!, Line: c.GetProperty("line").GetInt32()));

        foreach (var (name, loc) in webApiCtrls)
        {
            await AssertSourceContainsSymbolAsync(srvDir, loc.Path, loc.Line, name);
        }

        foreach (var a in srvRoot.GetProperty("web_api_actions").EnumerateArray())
        {
            var ctrlName = a.GetProperty("controller").GetString()!;
            var actName = a.GetProperty("name").GetString()!;
            var line = a.GetProperty("line").GetInt32();
            var relPath = webApiCtrls[ctrlName].Path;
            await AssertSourceContainsSymbolAsync(srvDir, relPath, line, actName);
        }

        foreach (var ep in srvRoot.GetProperty("config_endpoints").EnumerateArray())
        {
            var line = ep.GetProperty("line").GetInt32();
            var binding = ep.GetProperty("binding").GetString()!;
            await AssertSourceContainsSymbolAsync(srvDir, "LegacyServices.Soap/Web.config", line, binding);
        }

        // 2. golden-mvc-core
        var mvcDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-mvc-core");
        using var mvcDoc = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(mvcDir, "expected-facts.json")));
        var mvcRoot = mvcDoc.RootElement;

        var mvcCtrls = mvcRoot.GetProperty("controllers").EnumerateArray().ToDictionary(
            c => c.GetProperty("name").GetString()!,
            c => c.GetProperty("file").GetString()!);

        foreach (var a in mvcRoot.GetProperty("actions").EnumerateArray())
        {
            var ctrlName = a.GetProperty("controller").GetString()!;
            var actName = a.GetProperty("action").GetString()!;
            var line = a.GetProperty("line").GetInt32();
            var relPath = ctrlName == "MinimalApi" ? "NetCoreModern.Api/Program.cs" : mvcCtrls[ctrlName];
            await AssertSourceContainsSymbolAsync(mvcDir, relPath, line, actName);
        }

        foreach (var di in mvcRoot.GetProperty("di_registrations").EnumerateArray())
        {
            var file = di.GetProperty("file").GetString()!;
            var line = di.GetProperty("line").GetInt32();
            var sym = di.TryGetProperty("implementation_type", out var imp) && imp.ValueKind != JsonValueKind.Null && !string.IsNullOrEmpty(imp.GetString())
                ? imp.GetString()!
                : di.GetProperty("service_type").GetString()!;
            await AssertSourceContainsSymbolAsync(mvcDir, file, line, sym);
        }

        foreach (var f in mvcRoot.GetProperty("filters").EnumerateArray())
        {
            var file = f.GetProperty("file").GetString()!;
            var line = f.GetProperty("line").GetInt32();
            var name = f.GetProperty("filter_name").GetString()!;
            await AssertSourceContainsSymbolAsync(mvcDir, file, line, name);
        }

        foreach (var mw in mvcRoot.GetProperty("pipeline_middlewares").EnumerateArray())
        {
            var line = mw.GetProperty("line").GetInt32();
            var name = mw.GetProperty("middleware").GetString()!;
            var file = mw.TryGetProperty("file", out var f) && f.ValueKind != JsonValueKind.Null
                ? f.GetString()!
                : "NetCoreModern.Api/Program.cs";
            await AssertSourceContainsSymbolAsync(mvcDir, file, line, name);
        }

        foreach (var vl in mvcRoot.GetProperty("view_links").EnumerateArray())
        {
            var file = vl.GetProperty("file").GetString()!;
            var line = vl.GetProperty("line").GetInt32();
            var act = vl.GetProperty("action").GetString()!;
            await AssertSourceContainsSymbolAsync(mvcDir, file, line, act);
        }

        // 3. golden-webforms
        var wfDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-webforms");
        using var wfDoc = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(wfDir, "expected-facts.json")));
        var wfRoot = wfDoc.RootElement;

        foreach (var t in wfRoot.GetProperty("types").EnumerateArray())
        {
            var name = t.GetProperty("name").GetString()!;
            if (t.TryGetProperty("file", out var fileProp))
            {
                var file = fileProp.GetString()!;
                var line = t.GetProperty("line").GetInt32();
                await AssertSourceContainsSymbolAsync(wfDir, file, line, name);
            }
            else if (t.TryGetProperty("locations", out var locs))
            {
                foreach (var loc in locs.EnumerateArray())
                {
                    var file = loc.GetProperty("file").GetString()!;
                    var line = loc.GetProperty("line").GetInt32();
                    await AssertSourceContainsSymbolAsync(wfDir, file, line, name);
                }
            }
        }

        foreach (var m in wfRoot.GetProperty("members").EnumerateArray())
        {
            var file = m.GetProperty("file").GetString()!;
            var line = m.GetProperty("line").GetInt32();
            var name = m.GetProperty("name").GetString()!;
            // .ctor symbols appear as class constructors in source
            if (name == ".ctor")
            {
                var typeFullName = m.GetProperty("type_full_name").GetString()!;
                var shortName = typeFullName.Split('.').Last();
                await AssertSourceContainsSymbolAsync(wfDir, file, line, shortName);
            }
            else
            {
                await AssertSourceContainsSymbolAsync(wfDir, file, line, name);
            }
        }

        foreach (var c in wfRoot.GetProperty("config_entries").EnumerateArray())
        {
            var file = c.GetProperty("file").GetString()!;
            var line = c.GetProperty("line").GetInt32();
            var key = c.GetProperty("key").GetString()!;
            // Config keys like allow_roles correspond to XML elements <allow roles=...
            var expectedText = key == "allow_roles" ? "allow" : key;
            await AssertSourceContainsSymbolAsync(wfDir, file, line, expectedText);
        }

        foreach (var mc in wfRoot.GetProperty("markup_controls").EnumerateArray())
        {
            var file = mc.GetProperty("file").GetString()!;
            var line = mc.GetProperty("line").GetInt32();
            var id = mc.TryGetProperty("id", out var idProp) && idProp.ValueKind != JsonValueKind.Null
                ? idProp.GetString()!
                : mc.GetProperty("tag_name").GetString()!;
            await AssertSourceContainsSymbolAsync(wfDir, file, line, id);
        }

        foreach (var me in wfRoot.GetProperty("markup_events").EnumerateArray())
        {
            var file = me.GetProperty("file").GetString()!;
            var line = me.GetProperty("line").GetInt32();
            var evt = me.GetProperty("event").GetString()!;
            await AssertSourceContainsSymbolAsync(wfDir, file, line, evt);
        }

        foreach (var md in wfRoot.GetProperty("markup_directives").EnumerateArray())
        {
            var file = md.GetProperty("file").GetString()!;
            var line = md.GetProperty("line").GetInt32();
            var dir = md.GetProperty("directive").GetString()!;
            await AssertSourceContainsSymbolAsync(wfDir, file, line, dir);
        }
    }

    private static async Task AssertSourceContainsSymbolAsync(string fixtureDir, string relativePath, int line, string symbol)
    {
        var fullPath = Path.Combine(fixtureDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Assert.That(File.Exists(fullPath), Is.True, $"File {relativePath} must exist.");
        var lines = await File.ReadAllLinesAsync(fullPath);
        Assert.That(lines.Length, Is.GreaterThanOrEqualTo(line), $"Line {line} exceeds total lines ({lines.Length}) in {relativePath}.");
        var lineContent = lines[line - 1];
        Assert.That(lineContent, Does.Contain(symbol), $"File {relativePath} at line {line} must contain symbol '{symbol}'. Actual: '{lineContent.Trim()}'.");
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
