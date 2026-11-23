using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Parsing;
using AppBrief.Extractors.Code.Scanning;
using AppBrief.Extractors.Code.Stage;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class CSharpExtractorTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _fixtureDir;

    public CSharpExtractorTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"AppBrief_CodeTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);

        var testDir = TestContext.CurrentContext.TestDirectory;
        var dir = new DirectoryInfo(testDir);
        string? repoRoot = null;
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            {
                repoRoot = dir.FullName;
                break;
            }
            dir = dir.Parent;
        }

        _fixtureDir = Path.Combine(repoRoot!, "tests", "fixtures", "golden-webforms");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch (IOException)
        {
            // Allowed during test cleanup on Windows
        }
    }

    [Test]
    public void Roslyn_ExtractsComplexClass_WithNested_Generics_Attributes_AndMembers()
    {
        var code = """
            namespace MyNamespace.Services
            {
                [System.Serializable]
                [CustomAttr("key", Value = 123)]
                public class OrderService<T> : BaseService, IOrderService, IDisposable where T : class
                {
                    public static readonly string DefaultName = "Order";
                    public int MaxRetries { get; set; } = 3;

                    public OrderService(int retries)
                    {
                        MaxRetries = retries;
                    }

                    public async System.Threading.Tasks.Task<bool> ProcessOrderAsync(int orderId, string comment)
                    {
                        return true;
                    }

                    public class NestedHelper
                    {
                        public void Help() { }
                    }
                }
            }
            """;

        var result = CSharpSyntaxExtractor.ExtractFile("OrderService.cs", "Services/OrderService.cs", "MyProj", code);

        Assert.That(result.HasSyntaxErrors, Is.False);
        Assert.That(result.Types.Count, Is.EqualTo(2));

        var mainType = result.Types.First(t => t.Name == "OrderService");
        Assert.That(mainType.TypeFqn, Is.EqualTo("MyNamespace.Services.OrderService`1"));
        Assert.That(mainType.Kind, Is.EqualTo("class"));
        Assert.That(mainType.BaseTypes, Does.Contain("BaseService"));
        Assert.That(mainType.Interfaces, Does.Contain("IOrderService"));
        Assert.That(mainType.Interfaces, Does.Contain("IDisposable"));
        Assert.That(mainType.Attributes.Count, Is.EqualTo(2));
        Assert.That(mainType.Members.Count, Is.EqualTo(4));

        var nestedType = result.Types.First(t => t.Name == "NestedHelper");
        Assert.That(nestedType.IsNested, Is.True);
        Assert.That(nestedType.ParentTypeFqn, Is.EqualTo("MyNamespace.Services.OrderService`1"));
        Assert.That(nestedType.TypeFqn, Is.EqualTo("MyNamespace.Services.OrderService`1+NestedHelper"));
    }

    [Test]
    public void Roslyn_ExtractsReflectionPatterns_Correctly()
    {
        var code = """
            using System;
            using System.Reflection;

            public class ReflectionDemo
            {
                public void Run()
                {
                    var t = Type.GetType("Some.External.Type");
                    var instance = Activator.CreateInstance(t);
                    var asm = Assembly.Load("DynamicAssembly");
                    var method = t.GetMethod("Execute");
                    method.Invoke(instance, null);
                    dynamic d = instance;
                    d.DoSomething();
                }
            }
            """;

        var result = CSharpSyntaxExtractor.ExtractFile("Demo.cs", "Demo.cs", "MyProj", code);

        Assert.That(result.HasSyntaxErrors, Is.False);
        Assert.That(result.ReflectionPatterns.Count, Is.EqualTo(4));

        var patternTypes = result.ReflectionPatterns.Select(p => p.PatternType).ToList();
        Assert.That(patternTypes, Does.Contain("Activator.CreateInstance / Type.GetType"));
        Assert.That(patternTypes, Does.Contain("Assembly.Load"));
        Assert.That(patternTypes, Does.Contain("MethodInfo.Invoke"));
        Assert.That(patternTypes, Does.Contain("dynamic"));
    }

    [Test]
    public void Roslyn_FailingFileWithSyntaxErrors_DoesNotThrow_AndRecordsDiagnostics()
    {
        var code = "public class BrokenClass { def invalid python syntax here !@# }";
        var result = CSharpSyntaxExtractor.ExtractFile("Broken.cs", "Broken.cs", "MyProj", code);

        Assert.That(result.HasSyntaxErrors, Is.True);
        Assert.That(result.ErrorMessages.Count, Is.GreaterThan(0));
    }

    [Test]
    public async Task GoldenWebForms_FullPipelineRun_MatchesExpectedFacts()
    {
        var factStorePath = Path.Combine(_tempDir, "facts.db");
        var coveragePath = Path.Combine(_tempDir, "coverage.db");
        var runStatePath = Path.Combine(_tempDir, "runstate.db");

        using var factStore = new SqliteFactStore(factStorePath);
        await factStore.InitializeAsync();

        await using var coverageLedger = new SqliteCoverageLedger(coveragePath);
        await coverageLedger.InitializeAsync();

        using var runStateStore = new SqliteRunStateStore(runStatePath);
        await runStateStore.InitializeAsync();

        var inventoryStage = new CodeInventoryStage(factStore, coverageLedger, _fixtureDir);
        var csharpStage = new CSharpExtractorStage(factStore, coverageLedger, _fixtureDir);

        // Run inventory stage
        var inventoryStatus = await inventoryStage.ExecuteAsync(new TestProgressReporter());
        Assert.That(inventoryStatus, Is.EqualTo(WorkStatus.Done));

        // Verify inventory facts
        var projects = new List<Fact>();
        await foreach (var p in factStore.QueryByTypeAsync(EntityType.Project))
        {
            projects.Add(p);
        }
        Assert.That(projects.Count, Is.EqualTo(4), "Must discover exactly 4 projects");

        var files = new List<Fact>();
        await foreach (var f in factStore.QueryByTypeAsync(EntityType.Document))
        {
            files.Add(f);
        }
        Assert.That(files.Count, Is.EqualTo(67), "Must discover exactly 67 C# files");

        // Run C# extraction stage units
        var units = await csharpStage.GetWorkUnitsAsync();
        Assert.That(units.Count, Is.EqualTo(4), "Must produce 1 work unit per project");

        foreach (var unit in units)
        {
            var res = await csharpStage.ExecuteUnitAsync(unit, new TestProgressReporter());
            Assert.That(res.Status, Is.EqualTo(WorkStatus.Done));
        }

        // Verify extracted types
        var extractedTypes = new List<Fact>();
        await foreach (var t in factStore.QueryByTypeAsync(EntityType.Type))
        {
            extractedTypes.Add(t);
        }

        var expectedJson = await File.ReadAllTextAsync(Path.Combine(_fixtureDir, "expected-facts.json"));
        using var expDoc = JsonDocument.Parse(expectedJson);
        var expectedTypeNames = expDoc.RootElement.GetProperty("types").EnumerateArray()
            .Select(x => x.GetProperty("full_name").GetString()!)
            .ToHashSet(StringComparer.Ordinal);

        var actualTypeNames = extractedTypes.Select(t => t.NaturalKey).ToHashSet(StringComparer.Ordinal);
        var diff = actualTypeNames.Except(expectedTypeNames).ToList();
        await TestContext.Out.WriteLineAsync($"Diff types: {string.Join(", ", diff)}");

        Assert.That(extractedTypes.Count, Is.EqualTo(54), $"Must extract exactly 54 types matching fixture manifest. Extra: {string.Join(", ", diff)}");

        // Verify members
        var extractedMembers = new List<Fact>();
        await foreach (var m in factStore.QueryByTypeAsync(EntityType.Member))
        {
            extractedMembers.Add(m);
        }
        Assert.That(extractedMembers.Count, Is.EqualTo(102), "Must extract exactly 102 members matching fixture manifest");

        // Verify config entries
        var configFacts = new List<Fact>();
        await foreach (var c in factStore.QueryByTypeAsync(EntityType.ConfigurationSetting))
        {
            configFacts.Add(c);
        }
        Assert.That(configFacts.Count, Is.EqualTo(8), "Must extract exactly 8 config entries");

        // AT-07 Verification: Planted secrets must never appear in raw form in any Fact or DisplayDataJson
        var plantedSecretsJson = await File.ReadAllTextAsync(Path.Combine(_fixtureDir, "planted-secrets.json"));
        using var secretsDoc = JsonDocument.Parse(plantedSecretsJson);
        var secretsList = secretsDoc.RootElement.EnumerateArray().Select(e => e.GetProperty("secret_value").GetString()!).ToList();

        foreach (var secret in secretsList)
        {
            foreach (var fact in configFacts)
            {
                Assert.That(fact.DisplayDataJson, Does.Not.Contain(secret), $"Planted secret '{secret}' found in config fact {fact.Name}!");
            }
            foreach (var fact in extractedTypes)
            {
                Assert.That(fact.DisplayDataJson, Does.Not.Contain(secret), $"Planted secret '{secret}' found in type fact {fact.Name}!");
            }
        }

        // FR-COD-18: Check missing assembly reference
        var allEntries = new List<CoverageEntry>();
        await foreach (var e in coverageLedger.GetAllEntriesAsync())
        {
            allEntries.Add(e);
        }

        var unresolvedEntries = allEntries.Where(e => e.Status == CoverageItemStatus.Unresolved).ToList();
        Assert.That(unresolvedEntries.Any(e => e.ItemIdentifier.Contains("MissingLegacyLib", StringComparison.OrdinalIgnoreCase)), Is.True,
            "FR-COD-18: Missing assembly 'MissingLegacyLib' must be recorded as Unresolved in coverage ledger");

        // AT-20 & FR-COV-01: Reflection patterns reported in coverage ledger
        var unsupportedEntries = allEntries.Where(e => e.Status == CoverageItemStatus.Unsupported).ToList();
        var reflectionEntries = unsupportedEntries.Where(e => e.ItemType == "ReflectionPattern").ToList();
        await TestContext.Out.WriteLineAsync($"Reflection entries: {string.Join(" | ", reflectionEntries.Select(r => $"{r.ItemIdentifier}: {r.Reason}"))}");
        Assert.That(reflectionEntries.Count, Is.EqualTo(4), "AT-20: Exactly 4 reflection patterns must be recorded in coverage ledger");

        // FR-INP-09: Exclusions reported in coverage ledger
        var skippedEntries = allEntries.Where(e => e.Status == CoverageItemStatus.Skipped).ToList();
        Assert.That(skippedEntries.Count, Is.GreaterThanOrEqualTo(6), "FR-INP-09: bin, obj, packages, .min.js, .min.css, .g.cs exclusions must be in coverage ledger");

        // Coverage summary completeness check (FR-COV-03): Has unsupported/unresolved/skipped, so can never claim 100% complete
        var summary = await coverageLedger.GetSummaryAsync();
        Assert.That(summary.UnsupportedCount, Is.GreaterThan(0));
        Assert.That(summary.UnresolvedCount, Is.GreaterThan(0));
        Assert.That(summary.IsComplete, Is.False);
        Assert.That(summary.SummaryText, Does.Not.Contain("Complete"));
    }

    [Test]
    public async Task IncrementalRerun_IsDeterministic_AndDoesNotDuplicateFacts()
    {
        var factStorePath = Path.Combine(_tempDir, "rerun_facts.db");
        var coveragePath = Path.Combine(_tempDir, "rerun_coverage.db");

        using var factStore = new SqliteFactStore(factStorePath);
        await factStore.InitializeAsync();

        await using var coverageLedger = new SqliteCoverageLedger(coveragePath);
        await coverageLedger.InitializeAsync();

        var inventoryStage = new CodeInventoryStage(factStore, coverageLedger, _fixtureDir);
        var csharpStage = new CSharpExtractorStage(factStore, coverageLedger, _fixtureDir);

        // Run 1
        await inventoryStage.ExecuteAsync(new TestProgressReporter());
        var units = await csharpStage.GetWorkUnitsAsync();
        foreach (var unit in units)
        {
            await csharpStage.ExecuteUnitAsync(unit, new TestProgressReporter());
        }

        int count1 = 0;
        await foreach (var _ in factStore.QueryByTypeAsync(EntityType.Type)) count1++;

        // Run 2 (re-run on identical store)
        await inventoryStage.ExecuteAsync(new TestProgressReporter());
        foreach (var unit in units)
        {
            await csharpStage.ExecuteUnitAsync(unit, new TestProgressReporter());
        }

        int count2 = 0;
        await foreach (var _ in factStore.QueryByTypeAsync(EntityType.Type)) count2++;

        Assert.That(count2, Is.EqualTo(count1), "Deterministic re-run must not duplicate facts in the Fact Store (NFR-REL-03/04)");
    }

    private sealed class TestProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
    }
}
