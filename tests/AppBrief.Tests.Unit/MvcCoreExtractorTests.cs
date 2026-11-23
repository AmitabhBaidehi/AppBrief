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
public sealed class MvcCoreExtractorTests : IDisposable
{
    private string _repoRoot = null!;
    private string _fixtureDir = null!;
    private readonly string _tempDbDir;

    public MvcCoreExtractorTests()
    {
        _tempDbDir = Path.Combine(Path.GetTempPath(), $"AppBrief_MvcTest_{Guid.NewGuid():N}");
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
        _fixtureDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-mvc-core");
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

    [Test]
    public async Task GoldenMvcCore_OracleVerification_MatchesExactCounts()
    {
        var factsPath = Path.Combine(_fixtureDir, "expected-facts.json");
        var factsJson = await File.ReadAllTextAsync(factsPath);
        using var factsDoc = JsonDocument.Parse(factsJson);
        var root = factsDoc.RootElement;

        using var store = CreateFactStore("mvc_oracle");
        await using var ledger = CreateTestCoverageLedger();

        // 1. Run inventory stage
        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        var invStatus = await invStage.ExecuteAsync(new TestProgressReporter());
        Assert.That(invStatus, Is.EqualTo(WorkStatus.Done));

        // 2. Run MvcCoreExtractorStage
        var mvcStage = new MvcCoreExtractorStage(store, ledger, _fixtureDir);
        var units = await mvcStage.GetWorkUnitsAsync();
        Assert.That(units.Count, Is.EqualTo(3), "Must discover 3 project work units.");

        foreach (var u in units)
        {
            var res = await mvcStage.ExecuteUnitAsync(u, new TestProgressReporter());
            Assert.That(res.Status, Is.EqualTo(WorkStatus.Done));
        }

        // 3. Direct Oracle Model Verification
        // Controllers (11)
        var expectedControllers = root.GetProperty("controllers").EnumerateArray().ToList();
        var actualControllers = new List<Fact>();
        await foreach (var f in store.QueryByTypeAsync(EntityType.Type))
        {
            if (f.ExtractionMethod == "RoslynMvc") actualControllers.Add(f);
        }
        Assert.That(actualControllers.Count, Is.EqualTo(11), "Must have exactly 11 controllers.");

        var expectedCtrlNames = expectedControllers.Select(c => c.GetProperty("name").GetString()).OrderBy(n => n).ToList();
        var actualCtrlNames = actualControllers.Select(c => c.Name).OrderBy(n => n).ToList();
        Assert.That(actualCtrlNames, Is.EqualTo(expectedCtrlNames));

        // Verify areas & route prefixes on controllers
        foreach (var ec in expectedControllers)
        {
            var name = ec.GetProperty("name").GetString()!;
            var expectedArea = ec.GetProperty("area").ValueKind == JsonValueKind.Null ? null : ec.GetProperty("area").GetString();
            var expectedPrefix = ec.GetProperty("route_prefix").GetString()!;

            var actual = actualControllers.First(c => c.Name == name);
            using var data = JsonDocument.Parse(actual.DisplayDataJson!);
            var actualArea = data.RootElement.GetProperty("Area").ValueKind == JsonValueKind.Null ? null : data.RootElement.GetProperty("Area").GetString();
            var actualPrefix = data.RootElement.GetProperty("RoutePrefix").GetString();

            Assert.That(actualArea, Is.EqualTo(expectedArea), $"Area mismatch for controller {name}");
            Assert.That(actualPrefix, Is.EqualTo(expectedPrefix), $"RoutePrefix mismatch for controller {name}");
        }

        // Actions (23)
        var expectedActions = root.GetProperty("actions").EnumerateArray().ToList();
        var actualActions = new List<Fact>();
        await foreach (var f in store.QueryByTypeAsync(EntityType.Member))
        {
            if (f.ExtractionMethod == "RoslynMvc") actualActions.Add(f);
        }
        Assert.That(actualActions.Count, Is.EqualTo(23), "Must have exactly 23 actions.");

        foreach (var ea in expectedActions)
        {
            var ctrl = ea.GetProperty("controller").GetString()!;
            var act = ea.GetProperty("action").GetString()!;
            var verb = ea.GetProperty("http_verb").GetString()!;
            var route = ea.GetProperty("route").GetString()!;
            var line = ea.GetProperty("line").GetInt32();

            var match = actualActions.FirstOrDefault(a =>
            {
                using var d = JsonDocument.Parse(a.DisplayDataJson!);
                return d.RootElement.GetProperty("Controller").GetString() == ctrl &&
                       d.RootElement.GetProperty("Action").GetString() == act &&
                       d.RootElement.GetProperty("HttpVerb").GetString() == verb &&
                       d.RootElement.GetProperty("Route").GetString() == route &&
                       d.RootElement.GetProperty("Line").GetInt32() == line;
            });

            Assert.That(match, Is.Not.Null, $"Expected action {ctrl}.{act} [{verb}] route '{route}' at line {line} not found.");
        }

        // Razor Views (2) & Razor Pages (1)
        var actualPages = new List<Fact>();
        await foreach (var p in store.QueryByTypeAsync(EntityType.Page))
        {
            actualPages.Add(p);
        }
        var views = actualPages.Where(p => p.ExtractionMethod == "RazorViewScanner").ToList();
        var rpages = actualPages.Where(p => p.ExtractionMethod == "RazorPageScanner").ToList();
        Assert.That(views.Count, Is.EqualTo(2), "Must have exactly 2 Razor views.");
        Assert.That(rpages.Count, Is.EqualTo(1), "Must have exactly 1 Razor page.");

        // View Links (2)
        var actualLinks = new List<Fact>();
        await foreach (var r in store.QueryByTypeAsync(EntityType.Route))
        {
            if (r.ExtractionMethod == "RazorViewLinker") actualLinks.Add(r);
        }
        Assert.That(actualLinks.Count, Is.EqualTo(2), "Must have exactly 2 view links.");

        // DI Registrations (6)
        var actualDi = new List<Fact>();
        await foreach (var c in store.QueryByTypeAsync(EntityType.ConfigurationSetting))
        {
            if (c.ExtractionMethod == "RoslynDi") actualDi.Add(c);
        }
        Assert.That(actualDi.Count, Is.EqualTo(6), "Must have exactly 6 DI registrations.");

        // Middleware pipeline
        var expectedMw = root.GetProperty("pipeline_middlewares").EnumerateArray().ToList();
        var actualMw = new List<Fact>();
        await foreach (var c in store.QueryByTypeAsync(EntityType.ConfigurationSetting))
        {
            if (c.ExtractionMethod == "RoslynMiddleware") actualMw.Add(c);
        }
        Assert.That(actualMw.Count, Is.EqualTo(expectedMw.Count), $"Must have exactly {expectedMw.Count} middleware pipeline entries matching oracle.");

        // Filters (1)
        var actualFilters = new List<Fact>();
        await foreach (var c in store.QueryByTypeAsync(EntityType.ConfigurationSetting))
        {
            if (c.ExtractionMethod == "RoslynFilter") actualFilters.Add(c);
        }
        Assert.That(actualFilters.Count, Is.EqualTo(1), "Must have exactly 1 filter registration.");
    }

    [Test]
    public async Task GoldenMvcCore_IdempotentRun_ProducesIdenticalCounts()
    {
        using var store = CreateFactStore("mvc_idempotent");
        await using var ledger = CreateTestCoverageLedger();

        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        await invStage.ExecuteAsync(new TestProgressReporter());

        var mvcStage = new MvcCoreExtractorStage(store, ledger, _fixtureDir);
        var units = await mvcStage.GetWorkUnitsAsync();
        foreach (var u in units)
        {
            await mvcStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        // Count after run 1
        var counts1 = await GetFactCountsAsync(store);

        // Run second time on same store
        foreach (var u in units)
        {
            await mvcStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        var counts2 = await GetFactCountsAsync(store);
        Assert.That(counts2, Is.EqualTo(counts1), "Second run must not produce duplicate facts.");
    }

    [Test]
    public async Task GoldenMvcCore_PlantedSecrets_MaskedEverywhere()
    {
        var secretsPath = Path.Combine(_fixtureDir, "planted-secrets.json");
        var secretsJson = await File.ReadAllTextAsync(secretsPath);
        using var secDoc = JsonDocument.Parse(secretsJson);
        var plantedSecrets = secDoc.RootElement.EnumerateArray()
            .Select(s => s.GetProperty("raw_value").GetString()!)
            .ToList();

        using var store = CreateFactStore("mvc_secrets");
        await using var ledger = CreateTestCoverageLedger();

        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        await invStage.ExecuteAsync(new TestProgressReporter());

        var mvcStage = new MvcCoreExtractorStage(store, ledger, _fixtureDir);
        var units = await mvcStage.GetWorkUnitsAsync();
        foreach (var u in units)
        {
            await mvcStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        // Verify none of the planted secrets appear in any fact Name, NaturalKey, or DisplayDataJson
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

    [Test]
    public async Task MvcCoreExtractor_SyntheticStartupAndModels_ExtractsMiddlewareAndModels()
    {
        var tempProj = Path.Combine(_tempDbDir, $"SyntheticMvc_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempProj);
        try
        {
            // 1. Synthetic Startup.cs with Configure & ConfigureServices
            var startupCode = """
            using Microsoft.AspNetCore.Builder;
            using Microsoft.Extensions.DependencyInjection;
            namespace SyntheticApp;
            public class Startup
            {
                public void ConfigureServices(IServiceCollection services)
                {
                    services.AddScoped<ISampleService, SampleService>();
                }
                public void Configure(IApplicationBuilder app)
                {
                    app.UseHttpsRedirection();
                    app.UseStaticFiles();
                    app.UseRouting();
                }
            }
            public class FilterConfig
            {
                public static void RegisterGlobalFilters(object filters)
                {
                    filters.Add(new CustomGlobalFilter());
                }
            }
            public class CustomGlobalFilter { }
            public interface ISampleService { }
            public class SampleService : ISampleService { }
            """;
            await File.WriteAllTextAsync(Path.Combine(tempProj, "Startup.cs"), startupCode);

            // 2. Synthetic Controller with action parameters, models and filters
            var ctrlCode = """
            using Microsoft.AspNetCore.Mvc;
            namespace SyntheticApp.Controllers;
            public class OrderInputModel { public int Quantity { get; set; } }
            public class OrderResultModel { public bool Success { get; set; } }
            public class CustomSampleFilter : ActionFilterAttribute { }

            [Route("api/[controller]")]
            public class OrdersController : ControllerBase
            {
                [HttpPost("place")]
                [CustomSampleFilter]
                public ActionResult<OrderResultModel> PlaceOrder([FromBody] OrderInputModel input)
                {
                    return Ok(new OrderResultModel { Success = true });
                }
            }
            """;
            await File.WriteAllTextAsync(Path.Combine(tempProj, "OrdersController.cs"), ctrlCode);

            // 3. Synthetic cshtml with @model
            var viewCode = """
            @model SyntheticApp.Controllers.OrderResultModel
            <h1>Order Success</h1>
            """;
            var viewsDir = Path.Combine(tempProj, "Views");
            Directory.CreateDirectory(viewsDir);
            await File.WriteAllTextAsync(Path.Combine(viewsDir, "Success.cshtml"), viewCode);

            // 4. Run extractor
            var result = MvcCoreExtractor.Extract(
                tempProj,
                "SyntheticApp",
                "SyntheticApp",
                new[] { Path.Combine(tempProj, "Startup.cs"), Path.Combine(tempProj, "OrdersController.cs") },
                new[] { Path.Combine(viewsDir, "Success.cshtml") },
                CancellationToken.None);

            // Assert middleware extracted in order from Configure
            Assert.That(result.PipelineMiddlewares.Count, Is.EqualTo(3));
            Assert.That(result.PipelineMiddlewares[0].MiddlewareName, Is.EqualTo("UseHttpsRedirection"));
            Assert.That(result.PipelineMiddlewares[1].MiddlewareName, Is.EqualTo("UseStaticFiles"));
            Assert.That(result.PipelineMiddlewares[2].MiddlewareName, Is.EqualTo("UseRouting"));

            // Assert DI registration from ConfigureServices
            Assert.That(result.DiRegistrations.Count, Is.EqualTo(1));
            Assert.That(result.DiRegistrations[0].ServiceType, Is.EqualTo("ISampleService"));

            // Assert controller & action
            Assert.That(result.Controllers.Count, Is.EqualTo(1));
            Assert.That(result.Actions.Count, Is.EqualTo(1));
            Assert.That(result.Actions[0].ActionName, Is.EqualTo("PlaceOrder"));

            // Assert Razor view model
            Assert.That(result.RazorViews.Count, Is.EqualTo(1));
            Assert.That(result.RazorViews[0].ModelType, Is.EqualTo("SyntheticApp.Controllers.OrderResultModel"));

            // Assert custom filter
            Assert.That(result.Filters.Count, Is.EqualTo(1));
            Assert.That(result.Filters[0].FilterName, Is.EqualTo("CustomGlobalFilter"));
        }
        finally
        {
            if (Directory.Exists(tempProj))
            {
                try { Directory.Delete(tempProj, recursive: true); } catch (IOException) { }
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

    private static SqliteCoverageLedger CreateTestCoverageLedger()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"coverage_{Guid.NewGuid():N}.db");
        var ledger = new SqliteCoverageLedger(tempFile);
        ledger.InitializeAsync().AsTask().GetAwaiter().GetResult();
        return ledger;
    }

    private sealed class TestProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
    }
}
