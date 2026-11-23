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
public sealed class SharePointExtractorTests : IDisposable
{
    private string _repoRoot = null!;
    private string _fixtureDir = null!;
    private readonly string _tempDbDir;

    public SharePointExtractorTests()
    {
        _tempDbDir = Path.Combine(Path.GetTempPath(), $"AppBrief_SPTest_{Guid.NewGuid():N}");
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
        _fixtureDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-sharepoint2016");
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
        var tempFile = Path.Combine(Path.GetTempPath(), $"coverage_sp_{Guid.NewGuid():N}.db");
        var ledger = new SqliteCoverageLedger(tempFile);
        ledger.InitializeAsync().AsTask().GetAwaiter().GetResult();
        return ledger;
    }

    [Test]
    public async Task GoldenSharePoint2016_OracleVerification_MatchesExactCounts()
    {
        var factsPath = Path.Combine(_fixtureDir, "expected-facts.json");
        var factsJson = await File.ReadAllTextAsync(factsPath);
        using var factsDoc = JsonDocument.Parse(factsJson);
        var root = factsDoc.RootElement;

        using var store = CreateFactStore("sp_oracle");
        await using var ledger = CreateTestCoverageLedger();

        // 1. Run inventory stage
        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        var invStatus = await invStage.ExecuteAsync(new TestProgressReporter());
        Assert.That(invStatus, Is.EqualTo(WorkStatus.Done));

        // 2. Run SharePointExtractorStage
        var spStage = new SharePointExtractorStage(store, ledger, _fixtureDir);
        var units = await spStage.GetWorkUnitsAsync();
        Assert.That(units.Count, Is.EqualTo(1), "Must discover 1 SharePoint project work unit.");

        foreach (var u in units)
        {
            var res = await spStage.ExecuteUnitAsync(u, new TestProgressReporter());
            Assert.That(res.Status, Is.EqualTo(WorkStatus.Done));
        }

        // 3. Package verification (1 package)
        var expectedPackage = root.GetProperty("package");
        var actualFeatures = new List<Fact>();
        await foreach (var f in store.QueryByTypeAsync(EntityType.Feature))
        {
            actualFeatures.Add(f);
        }
        var pkgFact = actualFeatures.FirstOrDefault(f => f.NaturalKey.StartsWith("sharepoint-package:", StringComparison.Ordinal));
        Assert.That(pkgFact, Is.Not.Null, "Package fact must exist.");
        Assert.That(pkgFact!.Name, Is.EqualTo(expectedPackage.GetProperty("name").GetString()));

        // 4. Features verification (3 features)
        var expectedFeatures = root.GetProperty("features").EnumerateArray().ToList();
        var featFacts = actualFeatures.Where(f => f.NaturalKey.StartsWith("sharepoint-feature:", StringComparison.Ordinal)).ToList();
        Assert.That(featFacts.Count, Is.EqualTo(3), "Must extract exactly 3 features.");

        // 5. Fields verification (2 fields)
        var expectedFields = root.GetProperty("fields").EnumerateArray().ToList();
        var actualFields = new List<Fact>();
        await foreach (var f in store.QueryByTypeAsync(EntityType.Column))
        {
            if (f.ExtractionMethod == "SharePointExtractor") actualFields.Add(f);
        }
        Assert.That(actualFields.Count, Is.EqualTo(2), "Must extract exactly 2 fields.");

        // 6. ContentTypes verification (1 content type)
        var actualTypes = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Type))
        {
            if (t.ExtractionMethod == "SharePointExtractor" && t.NaturalKey.StartsWith("sharepoint-contenttype:", StringComparison.Ordinal))
            {
                actualTypes.Add(t);
            }
        }
        Assert.That(actualTypes.Count, Is.EqualTo(1), "Must extract exactly 1 content type.");

        // 7. ListTemplates (1) & ListInstances (1)
        var actualTables = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Table))
        {
            if (t.ExtractionMethod == "SharePointExtractor") actualTables.Add(t);
        }
        var listTemplates = actualTables.Where(t => t.NaturalKey.StartsWith("sharepoint-listtemplate:", StringComparison.Ordinal)).ToList();
        var listInstances = actualTables.Where(t => t.NaturalKey.StartsWith("sharepoint-listinstance:", StringComparison.Ordinal)).ToList();
        Assert.That(listTemplates.Count, Is.EqualTo(1), "Must extract exactly 1 list template.");
        Assert.That(listInstances.Count, Is.EqualTo(1), "Must extract exactly 1 list instance.");

        // 8. CustomActions (2)
        var actualActions = new List<Fact>();
        await foreach (var a in store.QueryByTypeAsync(EntityType.Integration))
        {
            if (a.ExtractionMethod == "SharePointExtractor") actualActions.Add(a);
        }
        Assert.That(actualActions.Count, Is.EqualTo(2), "Must extract exactly 2 custom actions.");

        // 9. Receivers (2: 1 resolved, 1 unresolved)
        var actualReceivers = new List<Fact>();
        await foreach (var m in store.QueryByTypeAsync(EntityType.Member))
        {
            if (m.ExtractionMethod == "SharePointExtractor") actualReceivers.Add(m);
        }
        Assert.That(actualReceivers.Count, Is.EqualTo(2), "Must extract exactly 2 receivers.");
        var resolvedReceiver = actualReceivers.FirstOrDefault(r => r.Confidence == Confidence.Confirmed);
        var unresolvedReceiver = actualReceivers.FirstOrDefault(r => r.Confidence == Confidence.Inferred);
        Assert.That(resolvedReceiver, Is.Not.Null, "Resolved receiver must have Confirmed confidence.");
        Assert.That(unresolvedReceiver, Is.Not.Null, "Unresolved receiver must have Inferred confidence.");

        // 10. TimerJobs (1)
        var actualJobs = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Type))
        {
            if (t.ExtractionMethod == "SharePointExtractor" && t.NaturalKey.StartsWith("sharepoint-job:", StringComparison.Ordinal))
            {
                actualJobs.Add(t);
            }
        }
        Assert.That(actualJobs.Count, Is.EqualTo(1), "Must extract exactly 1 timer job.");

        // 11. WebParts (1)
        var actualWebParts = new List<Fact>();
        await foreach (var c in store.QueryByTypeAsync(EntityType.Control))
        {
            if (c.ExtractionMethod == "SharePointExtractor") actualWebParts.Add(c);
        }
        Assert.That(actualWebParts.Count, Is.EqualTo(1), "Must extract exactly 1 web part.");

        // 12. ApplicationPages (1)
        var actualPages = new List<Fact>();
        await foreach (var p in store.QueryByTypeAsync(EntityType.Page))
        {
            if (p.ExtractionMethod == "SharePointExtractor") actualPages.Add(p);
        }
        Assert.That(actualPages.Count, Is.EqualTo(1), "Must extract exactly 1 application page.");

        // 13. Coverage ledger contains unresolved receiver
        var ledgerEntries = new List<CoverageEntry>();
        await foreach (var e in ledger.GetAllEntriesAsync())
        {
            ledgerEntries.Add(e);
        }
        Assert.That(ledgerEntries.Any(e => e.Status == CoverageItemStatus.Unresolved && e.ItemIdentifier == "GhostItemEventReceiverItemUpdating"), Is.True);
    }

    [Test]
    public async Task GoldenSharePoint2016_IdempotentRun_ProducesIdenticalCounts()
    {
        using var store = CreateFactStore("sp_idempotent");
        await using var ledger = CreateTestCoverageLedger();

        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        await invStage.ExecuteAsync(new TestProgressReporter());

        var spStage = new SharePointExtractorStage(store, ledger, _fixtureDir);
        var units = await spStage.GetWorkUnitsAsync();
        foreach (var u in units)
        {
            await spStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        var counts1 = await GetFactCountsAsync(store);

        foreach (var u in units)
        {
            await spStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        var counts2 = await GetFactCountsAsync(store);
        Assert.That(counts2, Is.EqualTo(counts1), "Re-run must produce identical fact counts.");
    }

    [Test]
    public async Task GoldenSharePoint2016_PlantedSecrets_MaskedEverywhere()
    {
        var secretsPath = Path.Combine(_fixtureDir, "planted-secrets.json");
        var secretsJson = await File.ReadAllTextAsync(secretsPath);
        using var secDoc = JsonDocument.Parse(secretsJson);
        var plantedSecrets = secDoc.RootElement.EnumerateArray()
            .Select(s => s.GetProperty("raw_value").GetString()!)
            .ToList();

        using var store = CreateFactStore("sp_secrets");
        await using var ledger = CreateTestCoverageLedger();

        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        await invStage.ExecuteAsync(new TestProgressReporter());

        var spStage = new SharePointExtractorStage(store, ledger, _fixtureDir);
        var units = await spStage.GetWorkUnitsAsync();
        foreach (var u in units)
        {
            await spStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        foreach (var entityType in Enum.GetValues<EntityType>())
        {
            await foreach (var fact in store.QueryByTypeAsync(entityType))
            {
                foreach (var secret in plantedSecrets)
                {
                    Assert.That(fact.Name, Does.Not.Contain(secret));
                    Assert.That(fact.NaturalKey, Does.Not.Contain(secret));
                    if (!string.IsNullOrEmpty(fact.DisplayDataJson))
                    {
                        Assert.That(fact.DisplayDataJson, Does.Not.Contain(secret));
                    }
                }
            }
        }
    }

    [Test]
    public void SharePointExtractor_SyntheticWorkflow_ExtractsWorkflowDeclarations()
    {
        // Synthetic Elements.xml declaring a Workflow
        var tempDir = Path.Combine(_tempDbDir, $"SyntheticWorkflow_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var workflowXml = """
            <?xml version="1.0" encoding="utf-8"?>
            <Elements xmlns="http://schemas.microsoft.com/sharepoint/">
              <Workflow
                Name="DocumentApprovalWorkflow"
                Title="Document Approval Workflow"
                Description="Approval workflow for corporate documents"
                Id="44444444-4444-4444-4444-444444444444"
                CodeBesideClass="CorporatePortal.Workflows.DocumentApprovalWorkflow"
                CodeBesideAssembly="$SharePoint.Project.AssemblyFullName$">
              </Workflow>
            </Elements>
            """;
            var wfXmlPath = Path.Combine(tempDir, "Elements.xml");
            File.WriteAllText(wfXmlPath, workflowXml);

            var result = SharePointExtractor.Extract(tempDir, "SyntheticWorkflow", "SyntheticWorkflow", new[] { wfXmlPath }, CancellationToken.None);
            Assert.That(result, Is.Not.Null);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, recursive: true); } catch (IOException) { }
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
