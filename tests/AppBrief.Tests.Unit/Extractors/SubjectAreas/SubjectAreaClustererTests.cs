using System.Security.Cryptography;
using System.Text.Json;
using AppBrief.Contracts.Analysis;
using AppBrief.Contracts.Facts;
using AppBrief.Extractors.Database.SubjectAreas;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Extractors.SubjectAreas;

[TestFixture]
public sealed class SubjectAreaClustererTests
{
    private string _repoRoot = null!;
    private string _expectedFactsPath = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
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

        Assert.That(_repoRoot, Is.Not.Null);
        _expectedFactsPath = Path.Combine(_repoRoot, "tests", "fixtures", "db500", "expected-facts.json");
        Assert.That(File.Exists(_expectedFactsPath), Is.True);
    }

    [Test]
    public void IsolatedAndSelfReferencingTables_HandledCorrectly()
    {
        var tables = new List<TableClusterInput>
        {
            new("sales", "Orders", [new ForeignKeyClusterInput("FK_Orders_Self", "sales", "Orders")]),
            new("sales", "IsolatedLog", [])
        };

        var result = SubjectAreaClusterer.Cluster(tables, maxTablesPerArea: 40);

        Assert.That(result.SubjectAreas.Count, Is.EqualTo(1));
        var area = result.SubjectAreas[0];
        Assert.That(area.TableNames.Count, Is.EqualTo(2));
        Assert.That(area.TableNames, Does.Contain("sales.Orders"));
        Assert.That(area.TableNames, Does.Contain("sales.IsolatedLog"));
        Assert.That(result.TableToAreaMap["sales.Orders"], Is.EqualTo(area.AreaId));
        Assert.That(result.TableToAreaMap["sales.IsolatedLog"], Is.EqualTo(area.AreaId));
    }

    [Test]
    public void SizeConstraint_NeverExceedsTargetSize()
    {
        // 50 tables in a single schema with max size = 15
        var tables = new List<TableClusterInput>();
        for (int i = 1; i <= 50; i++)
        {
            var fks = i > 1 ? new List<ForeignKeyClusterInput> { new($"FK_{i}_{i - 1}", "crm", $"Table_{i - 1}") } : new List<ForeignKeyClusterInput>();
            tables.Add(new("crm", $"Table_{i:D2}", fks));
        }

        var result = SubjectAreaClusterer.Cluster(tables, maxTablesPerArea: 15);

        Assert.That(result.SubjectAreas.Count, Is.GreaterThan(1));
        foreach (var area in result.SubjectAreas)
        {
            Assert.That(area.TableNames.Count, Is.LessThanOrEqualTo(15), $"Subject area {area.Name} exceeded size 15 (was {area.TableNames.Count})");
        }

        // Every table covered exactly once
        Assert.That(result.TableToAreaMap.Count, Is.EqualTo(50));
        var allTables = result.SubjectAreas.SelectMany(a => a.TableNames).ToList();
        Assert.That(allTables.Count, Is.EqualTo(50));
        Assert.That(allTables.Distinct().Count(), Is.EqualTo(50));
    }

    [Test]
    public async Task ShuffledInputAndRepeatedRuns_OutputIs100PercentDeterministic()
    {
        var json = await File.ReadAllTextAsync(_expectedFactsPath);
        using var doc = JsonDocument.Parse(json);
        var tablesJson = doc.RootElement.GetProperty("tables").EnumerateArray();

        var inputs = new List<TableClusterInput>();
        foreach (var t in tablesJson)
        {
            var schema = t.GetProperty("schema").GetString()!;
            var name = t.GetProperty("name").GetString()!;
            var fks = new List<ForeignKeyClusterInput>();
            foreach (var fk in t.GetProperty("foreign_keys").EnumerateArray())
            {
                fks.Add(new ForeignKeyClusterInput(
                    fk.GetProperty("name").GetString()!,
                    fk.GetProperty("target_schema").GetString()!,
                    fk.GetProperty("target_table").GetString()!));
            }
            inputs.Add(new TableClusterInput(schema, name, fks));
        }

        Assert.That(inputs.Count, Is.EqualTo(500));

        // Baseline run
        var baseline = SubjectAreaClusterer.Cluster(inputs, maxTablesPerArea: 40);

        // Run 20 times with shuffled input order using cryptographically secure permutation
        for (int run = 1; run <= 20; run++)
        {
            var shuffled = inputs.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)).ToList();
            var current = SubjectAreaClusterer.Cluster(shuffled, maxTablesPerArea: 40);

            Assert.That(current.SubjectAreas.Count, Is.EqualTo(baseline.SubjectAreas.Count), $"Run {run}: SubjectArea count mismatch");
            for (int i = 0; i < baseline.SubjectAreas.Count; i++)
            {
                var baseArea = baseline.SubjectAreas[i];
                var curArea = current.SubjectAreas[i];

                Assert.That(curArea.AreaId, Is.EqualTo(baseArea.AreaId), $"Run {run}: Area ID mismatch");
                Assert.That(curArea.Name, Is.EqualTo(baseArea.Name), $"Run {run}: Area Name mismatch");
                Assert.That(curArea.TableNames, Is.EqualTo(baseArea.TableNames), $"Run {run}: Area TableNames mismatch");
            }

            Assert.That(current.TableToAreaMap, Is.EqualTo(baseline.TableToAreaMap), $"Run {run}: TableToAreaMap mismatch");
        }
    }

    [Test]
    public async Task EveryTableCoveredExactlyOnce_AndPersistedToFactStore()
    {
        var json = await File.ReadAllTextAsync(_expectedFactsPath);
        using var doc = JsonDocument.Parse(json);
        var tablesJson = doc.RootElement.GetProperty("tables").EnumerateArray();

        var inputs = new List<TableClusterInput>();
        foreach (var t in tablesJson)
        {
            var schema = t.GetProperty("schema").GetString()!;
            var name = t.GetProperty("name").GetString()!;
            var fks = new List<ForeignKeyClusterInput>();
            foreach (var fk in t.GetProperty("foreign_keys").EnumerateArray())
            {
                fks.Add(new ForeignKeyClusterInput(
                    fk.GetProperty("name").GetString()!,
                    fk.GetProperty("target_schema").GetString()!,
                    fk.GetProperty("target_table").GetString()!));
            }
            inputs.Add(new TableClusterInput(schema, name, fks));
        }

        var clusterResult = SubjectAreaClusterer.Cluster(inputs, maxTablesPerArea: 40);

        // Informational purity check against 12 schema ground truth
        int areaCount = clusterResult.SubjectAreas.Count;
        int maxAreaSize = clusterResult.SubjectAreas.Max(a => a.TableNames.Count);

        // Calculate purity: fraction of tables assigned to an area that shares the dominant schema
        int pureTables = 0;
        foreach (var area in clusterResult.SubjectAreas)
        {
            var schemaCounts = area.TableNames
                .Select(t => t.Split('.')[0])
                .GroupBy(s => s)
                .Select(g => g.Count())
                .Max();
            pureTables += schemaCounts;
        }
        double purity = (double)pureTables / inputs.Count;

        await TestContext.Out.WriteLineAsync($"Subject Areas: {areaCount}, Max Size: {maxAreaSize}, Purity: {purity:P1} ({pureTables}/{inputs.Count})");

        // Every table covered exactly once
        Assert.That(clusterResult.TableToAreaMap.Count, Is.EqualTo(500));
        var allTables = clusterResult.SubjectAreas.SelectMany(a => a.TableNames).ToList();
        Assert.That(allTables.Count, Is.EqualTo(500));
        Assert.That(allTables.Distinct().Count(), Is.EqualTo(500));

        // Persist to temporary Fact Store and verify relationships
        var tempDb = Path.Combine(Path.GetTempPath(), $"AppBrief_SATest_{Guid.NewGuid():N}.db");
        await using var store = new SqliteFactStore(tempDb);
        await store.InitializeAsync();
        try
        {
            // Seed Table facts first so foreign key constraints in FactStore pass
            var tableFacts = inputs.Select(inp =>
            {
                var naturalKey = $"db500:{inp.FullName}";
                var id = EntityIdGenerator.Compute(EntityType.Table, naturalKey);
                return (new Fact(
                    Id: id,
                    Type: EntityType.Table,
                    NaturalKey: naturalKey,
                    Name: inp.FullName,
                    Kind: FactKind.Extracted,
                    Confidence: Confidence.Confirmed,
                    Location: new SourceLocation(DatabaseObject: $"db500.{inp.FullName}"),
                    ExtractionMethod: "seed",
                    RunVersion: "1.0",
                    SourceHash: string.Empty), (IEnumerable<Relationship>?)null);
            }).ToList();

            await store.SaveBatchAsync(tableFacts);

            await SubjectAreaFactWriter.PersistSubjectAreasAsync(store, "db500", clusterResult);

            var areaFacts = new List<Fact>();
            await foreach (var f in store.QueryByTypeAsync(EntityType.Diagram))
            {
                areaFacts.Add(f);
            }

            Assert.That(areaFacts.Count, Is.EqualTo(areaCount));
            foreach (var af in areaFacts)
            {
                Assert.That(af.ExtractionMethod, Is.EqualTo("clustering"));
                Assert.That(af.Confidence, Is.EqualTo(Confidence.Confirmed));
            }
        }
        finally
        {
            await store.DisposeAsync();
            if (File.Exists(tempDb))
            {
                try { File.Delete(tempDb); } catch (IOException) { }
            }
        }
    }
}
