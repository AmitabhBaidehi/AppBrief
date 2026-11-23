using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Security;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Parsing;
using AppBrief.Extractors.Code.Stage;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class WebServicesExtractorTests : IDisposable
{
    private string _repoRoot = null!;
    private string _fixtureDir = null!;
    private readonly string _tempDbDir;

    public WebServicesExtractorTests()
    {
        _tempDbDir = Path.Combine(Path.GetTempPath(), $"AppBrief_ServicesTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDbDir);
    }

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
        _fixtureDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-services");
        Assert.That(Directory.Exists(_fixtureDir), Is.True, $"Fixture directory must exist at {_fixtureDir}");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDbDir))
            {
                Directory.Delete(_tempDbDir, recursive: true);
            }
        }
        catch (IOException)
        {
            // Best effort cleanup
        }
        catch (UnauthorizedAccessException)
        {
            // Best effort cleanup
        }
    }

    private SqliteFactStore CreateFactStore(string dbName)
    {
        var dbPath = Path.Combine(_tempDbDir, $"{dbName}.db");
        var store = new SqliteFactStore(dbPath);
        store.InitializeAsync().AsTask().GetAwaiter().GetResult();
        return store;
    }

    private static SqliteCoverageLedger CreateTestCoverageLedger()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"coverage_srv_{Guid.NewGuid():N}.db");
        var ledger = new SqliteCoverageLedger(tempFile);
        ledger.InitializeAsync().AsTask().GetAwaiter().GetResult();
        return ledger;
    }

    [Test]
    public async Task GoldenServices_OracleVerification_MatchesExactCounts()
    {
        var factsPath = Path.Combine(_fixtureDir, "expected-facts.json");
        var factsJson = await File.ReadAllTextAsync(factsPath);
        using var factsDoc = JsonDocument.Parse(factsJson);
        var root = factsDoc.RootElement;

        using var store = CreateFactStore("srv_oracle");
        await using var ledger = CreateTestCoverageLedger();

        // 1. Run inventory stage
        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        var invStatus = await invStage.ExecuteAsync(new TestProgressReporter());
        Assert.That(invStatus, Is.EqualTo(WorkStatus.Done));

        // 2. Run WebServicesExtractorStage
        var srvStage = new WebServicesExtractorStage(store, ledger, _fixtureDir);
        var units = await srvStage.GetWorkUnitsAsync();
        Assert.That(units.Count, Is.EqualTo(2), "Must discover 2 project work units.");

        foreach (var u in units)
        {
            var res = await srvStage.ExecuteUnitAsync(u, new TestProgressReporter());
            Assert.That(res.Status, Is.EqualTo(WorkStatus.Done));
        }

        // 3. Service Contracts (4): 1 ASMX + 3 WCF
        var expectedContracts = root.GetProperty("service_contracts").EnumerateArray().ToList();
        var actualContracts = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Type))
        {
            if (t.ExtractionMethod == "WebServicesExtractor" && !string.IsNullOrEmpty(t.DisplayDataJson) && t.DisplayDataJson.Contains("ContractType", StringComparison.Ordinal))
            {
                actualContracts.Add(t);
            }
        }
        Assert.That(actualContracts.Count, Is.EqualTo(4), "Must have exactly 4 service contracts.");

        foreach (var ec in expectedContracts)
        {
            var name = ec.GetProperty("name").GetString()!;
            var ctype = ec.GetProperty("contract_type").GetString()!;
            var ns = ec.GetProperty("namespace").GetString()!;
            var targetNs = ec.GetProperty("target_namespace").GetString()!;
            var line = ec.GetProperty("line").GetInt32();

            var match = actualContracts.FirstOrDefault(c =>
            {
                using var d = JsonDocument.Parse(c.DisplayDataJson!);
                return d.RootElement.GetProperty("Name").GetString() == name &&
                       d.RootElement.GetProperty("ContractType").GetString() == ctype &&
                       d.RootElement.GetProperty("Namespace").GetString() == ns &&
                       d.RootElement.GetProperty("TargetNamespace").GetString() == targetNs &&
                       d.RootElement.GetProperty("LineNumber").GetInt32() == line;
            });
            Assert.That(match, Is.Not.Null, $"Expected contract {name} ({ctype}) at line {line} not found.");
        }

        // 4. Operations (14)
        var expectedOperations = root.GetProperty("operations").EnumerateArray().ToList();
        var actualOperations = new List<Fact>();
        await foreach (var op in store.QueryByTypeAsync(EntityType.ServiceOperation))
        {
            actualOperations.Add(op);
        }
        Assert.That(actualOperations.Count, Is.EqualTo(14), "Must have exactly 14 operations.");

        foreach (var eo in expectedOperations)
        {
            var service = eo.GetProperty("service").GetString()!;
            var name = eo.GetProperty("name").GetString()!;
            var line = eo.GetProperty("line").GetInt32();
            var isOneWay = eo.GetProperty("is_one_way").GetBoolean();

            var match = actualOperations.FirstOrDefault(o =>
            {
                using var d = JsonDocument.Parse(o.DisplayDataJson!);
                return d.RootElement.GetProperty("Service").GetString() == service &&
                       d.RootElement.GetProperty("Name").GetString() == name &&
                       d.RootElement.GetProperty("Line").GetInt32() == line &&
                       d.RootElement.GetProperty("IsOneWay").GetBoolean() == isOneWay;
            });
            Assert.That(match, Is.Not.Null, $"Expected operation {service}.{name} at line {line} not found.");
        }

        // 5. Data Contracts (4)
        var expectedDc = root.GetProperty("data_contracts").EnumerateArray().ToList();
        var actualDc = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Type))
        {
            if (t.ExtractionMethod == "WebServicesExtractor" && !string.IsNullOrEmpty(t.DisplayDataJson) && !t.DisplayDataJson.Contains("ContractType", StringComparison.Ordinal))
            {
                actualDc.Add(t);
            }
        }
        Assert.That(actualDc.Count, Is.EqualTo(4), "Must have exactly 4 data contracts.");

        // 6. Config Endpoints (5)
        var expectedEndpoints = root.GetProperty("config_endpoints").EnumerateArray().ToList();
        var actualEndpoints = new List<Fact>();
        await foreach (var c in store.QueryByTypeAsync(EntityType.ConfigurationSetting))
        {
            if (c.ExtractionMethod == "WcfConfigParser")
            {
                actualEndpoints.Add(c);
            }
        }
        Assert.That(actualEndpoints.Count, Is.EqualTo(5), "Must have exactly 5 config endpoints.");

        foreach (var ee in expectedEndpoints)
        {
            var service = ee.GetProperty("service").GetString()!;
            var contract = ee.GetProperty("contract").GetString()!;
            var binding = ee.GetProperty("binding").GetString()!;
            var address = ee.GetProperty("address").GetString()!;
            var line = ee.GetProperty("line").GetInt32();

            var match = actualEndpoints.FirstOrDefault(e =>
            {
                using var d = JsonDocument.Parse(e.DisplayDataJson!);
                return d.RootElement.GetProperty("Service").GetString() == service &&
                       d.RootElement.GetProperty("Contract").GetString() == contract &&
                       d.RootElement.GetProperty("Binding").GetString() == binding &&
                       d.RootElement.GetProperty("Address").GetString() == address &&
                       d.RootElement.GetProperty("Line").GetInt32() == line;
            });
            Assert.That(match, Is.Not.Null, $"Expected endpoint {service} -> {contract} at line {line} not found.");
        }

        // 7. Unresolved Endpoints (1)
        var unresolvedEntries = new List<CoverageEntry>();
        await foreach (var entry in ledger.GetAllEntriesAsync())
        {
            if (entry.Status == CoverageItemStatus.Unresolved)
            {
                unresolvedEntries.Add(entry);
            }
        }
        Assert.That(unresolvedEntries.Count, Is.EqualTo(1), "Must have exactly 1 unresolved endpoint in coverage ledger.");
        Assert.That(unresolvedEntries[0].Reason, Does.Contain("LegacyServices.Soap.Contracts.IMissingRemoteContract"));

        // 8. Web API Controllers (3)
        var expectedWebApiControllers = root.GetProperty("web_api_controllers").EnumerateArray().ToList();
        var actualWebApiControllers = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Type))
        {
            if (t.ExtractionMethod == "WebApiExtractor")
            {
                actualWebApiControllers.Add(t);
            }
        }
        Assert.That(actualWebApiControllers.Count, Is.EqualTo(3), "Must have exactly 3 Web API controllers.");

        // 9. Web API Actions (8)
        var expectedWebApiActions = root.GetProperty("web_api_actions").EnumerateArray().ToList();
        var actualWebApiActions = new List<Fact>();
        await foreach (var m in store.QueryByTypeAsync(EntityType.Member))
        {
            if (m.ExtractionMethod == "WebApiExtractor")
            {
                actualWebApiActions.Add(m);
            }
        }
        Assert.That(actualWebApiActions.Count, Is.EqualTo(8), "Must have exactly 8 Web API actions.");

        foreach (var a in actualWebApiActions)
        {
            await TestContext.Out.WriteLineAsync($"Actual WebApi action: {a.DisplayDataJson}");
        }

        foreach (var wa in expectedWebApiActions)
        {
            var ctrl = wa.GetProperty("controller").GetString()!;
            var name = wa.GetProperty("name").GetString()!;
            var verb = wa.GetProperty("verb").GetString()!;
            var route = wa.GetProperty("route").GetString()!;
            var line = wa.GetProperty("line").GetInt32();

            var match = actualWebApiActions.FirstOrDefault(a =>
            {
                using var d = JsonDocument.Parse(a.DisplayDataJson!);
                return d.RootElement.GetProperty("Controller").GetString() == ctrl &&
                       d.RootElement.GetProperty("Name").GetString() == name &&
                       d.RootElement.GetProperty("Verb").GetString() == verb &&
                       d.RootElement.GetProperty("Route").GetString() == route &&
                       d.RootElement.GetProperty("Line").GetInt32() == line;
            });
            Assert.That(match, Is.Not.Null, $"Expected Web API action {ctrl}.{name} [{verb}] route '{route}' at line {line} not found.");
        }

        // 10. Interface Catalogue Items (14 operations + 8 Web API actions = 22 catalogue items)
        var actualCatalogue = new List<Fact>();
        await foreach (var cat in store.QueryByTypeAsync(EntityType.Integration))
        {
            if (cat.ExtractionMethod == "InterfaceCatalogue")
            {
                actualCatalogue.Add(cat);
            }
        }
        Assert.That(actualCatalogue.Count, Is.EqualTo(22), "Must have exactly 22 interface catalogue items.");
    }

    [Test]
    public async Task GoldenServices_IdempotentRun_ProducesIdenticalCounts()
    {
        using var store = CreateFactStore("srv_idempotent");
        await using var ledger = CreateTestCoverageLedger();

        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        await invStage.ExecuteAsync(new TestProgressReporter());

        var srvStage = new WebServicesExtractorStage(store, ledger, _fixtureDir);
        var units = await srvStage.GetWorkUnitsAsync();
        foreach (var u in units)
        {
            await srvStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        var counts1 = await GetFactCountsAsync(store);

        foreach (var u in units)
        {
            await srvStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        var counts2 = await GetFactCountsAsync(store);
        Assert.That(counts2, Is.EqualTo(counts1), "Second run must not duplicate facts in Fact Store.");
    }

    [Test]
    public async Task GoldenServices_PlantedSecrets_MaskedEverywhere()
    {
        var secretsPath = Path.Combine(_fixtureDir, "planted-secrets.json");
        var secretsJson = await File.ReadAllTextAsync(secretsPath);
        using var secDoc = JsonDocument.Parse(secretsJson);
        var plantedSecrets = secDoc.RootElement.EnumerateArray()
            .Select(s => s.GetProperty("raw_value").GetString()!)
            .ToList();

        using var store = CreateFactStore("srv_secrets");
        await using var ledger = CreateTestCoverageLedger();

        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        await invStage.ExecuteAsync(new TestProgressReporter());

        var srvStage = new WebServicesExtractorStage(store, ledger, _fixtureDir);
        var units = await srvStage.GetWorkUnitsAsync();
        foreach (var u in units)
        {
            await srvStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        foreach (var entityType in Enum.GetValues<EntityType>())
        {
            await foreach (var fact in store.QueryByTypeAsync(entityType))
            {
                foreach (var secret in plantedSecrets)
                {
                    Assert.That(fact.Name, Does.Not.Contain(secret), $"Fact {fact.Id} Name leaked secret {secret}");
                    Assert.That(fact.NaturalKey, Does.Not.Contain(secret), $"Fact {fact.Id} NaturalKey leaked secret {secret}");
                    if (!string.IsNullOrEmpty(fact.DisplayDataJson))
                    {
                        Assert.That(fact.DisplayDataJson, Does.Not.Contain(secret), $"Fact {fact.Id} DisplayDataJson leaked secret {secret}");
                    }
                }
            }
        }
    }

    private static async Task<Dictionary<string, int>> GetFactCountsAsync(SqliteFactStore store)
    {
        var dict = new Dictionary<string, int>();
        foreach (var entityType in Enum.GetValues<EntityType>())
        {
            int count = 0;
            await foreach (var _ in store.QueryByTypeAsync(entityType))
            {
                count++;
            }
            dict[entityType.ToString()] = count;
        }
        return dict;
    }

    private sealed class TestProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
    }
}
