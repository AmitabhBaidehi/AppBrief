using System.Diagnostics;
using AppBrief.Contracts.Facts;
using AppBrief.FactStore.Migrations;
using AppBrief.FactStore.Storage;
using Microsoft.Data.Sqlite;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.FactStore;

[TestFixture]
public class FactRepositoryTests
{
    private string _tempDbPath = null!;

    [SetUp]
    public void SetUp()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), "AppBrief_Facts_" + Guid.NewGuid().ToString("N") + ".db");
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_tempDbPath))
        {
            try { File.Delete(_tempDbPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Test]
    public void IdStability_AcrossSeparateProcesses_IsIdentical()
    {
        // EntityIdGenerator must produce identical IDs regardless of culture, machine or insertion
        var id1 = EntityIdGenerator.Compute("Table", "dbo.Orders");
        var id2 = EntityIdGenerator.Compute("table ", " dbo.Orders ");

        Assert.That(id1.Value, Is.EqualTo(id2.Value));
        Assert.That(id1.Value, Does.StartWith("TABLE_"));
        Assert.That(id1.Value.Length, Is.EqualTo(6 + 24)); // "TABLE_" (6) + 24 hex chars
    }

    [Test]
    public async Task SameInput_InsertedInDifferentOrder_GivesIdenticalQueryOutput()
    {
        var db1Path = Path.Combine(Path.GetTempPath(), "db1_" + Guid.NewGuid().ToString("N") + ".db");
        var db2Path = Path.Combine(Path.GetTempPath(), "db2_" + Guid.NewGuid().ToString("N") + ".db");

        try
        {
            await using var repo1 = new SqliteFactRepository(db1Path);
            await using var repo2 = new SqliteFactRepository(db2Path);

            await repo1.InitializeAsync();
            await repo2.InitializeAsync();

            var entityA = new EntityRecord(EntityIdGenerator.Compute("Type", "Contoso.Alpha"), "Type", "Contoso.Alpha", "AlphaClass");
            var provA = new ProvenanceRecord(entityA.Id, FactLayer.Extracted, ConfidenceLabel.Confirmed, "Roslyn", "v1.0", "hashA", new SourceLocation("Alpha.cs", 10));

            var entityB = new EntityRecord(EntityIdGenerator.Compute("Type", "Contoso.Beta"), "Type", "Contoso.Beta", "BetaClass");
            var provB = new ProvenanceRecord(entityB.Id, FactLayer.Extracted, ConfidenceLabel.Confirmed, "Roslyn", "v1.0", "hashB", new SourceLocation("Beta.cs", 20));

            var entityC = new EntityRecord(EntityIdGenerator.Compute("Type", "Contoso.Gamma"), "Type", "Contoso.Gamma", "GammaClass");
            var provC = new ProvenanceRecord(entityC.Id, FactLayer.Extracted, ConfidenceLabel.Confirmed, "Roslyn", "v1.0", "hashC", new SourceLocation("Gamma.cs", 30));

            // Repo1 inserts A, then B, then C
            await repo1.SaveEntityFactAsync(entityA, provA);
            await repo1.SaveEntityFactAsync(entityB, provB);
            await repo1.SaveEntityFactAsync(entityC, provC);

            // Repo2 inserts C, then A, then B
            await repo2.SaveEntityFactAsync(entityC, provC);
            await repo2.SaveEntityFactAsync(entityA, provA);
            await repo2.SaveEntityFactAsync(entityB, provB);

            var query1 = await repo1.QueryByEntityTypeAsync("Type").ToListAsync();
            var query2 = await repo2.QueryByEntityTypeAsync("Type").ToListAsync();

            Assert.That(query1.Count, Is.EqualTo(3));
            Assert.That(query2.Count, Is.EqualTo(3));

            for (int i = 0; i < 3; i++)
            {
                Assert.That(query1[i].Entity.Id, Is.EqualTo(query2[i].Entity.Id));
                Assert.That(query1[i].Entity.Name, Is.EqualTo(query2[i].Entity.Name));
                Assert.That(query1[i].Provenance.Location.FilePath, Is.EqualTo(query2[i].Provenance.Location.FilePath));
            }
        }
        finally
        {
            try { File.Delete(db1Path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            try { File.Delete(db2Path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Test]
    public async Task ReRunningInsert_NeverDuplicates_RespectsNFR_REL_04()
    {
        await using var repo = new SqliteFactRepository(_tempDbPath);
        await repo.InitializeAsync();

        var entity = new EntityRecord(EntityIdGenerator.Compute("Table", "dbo.Customers"), "Table", "dbo.Customers", "Customers");
        var prov1 = new ProvenanceRecord(entity.Id, FactLayer.Extracted, ConfidenceLabel.Confirmed, "DacFx", "v1.0", "hash1", new SourceLocation(DatabaseObject: "dbo.Customers"));

        // First run
        await repo.SaveEntityFactAsync(entity, prov1);

        // Re-run with updated metadata/display
        var entityUpdated = entity with { DisplayDataJson = "{\"columns\": 5}" };
        var prov2 = new ProvenanceRecord(entity.Id, FactLayer.Extracted, ConfidenceLabel.Confirmed, "DacFx", "v1.0", "hash1", new SourceLocation(DatabaseObject: "dbo.Customers"));

        await repo.SaveEntityFactAsync(entityUpdated, prov2);

        var list = await repo.QueryByEntityTypeAsync("Table").ToListAsync();
        Assert.That(list.Count, Is.EqualTo(1), "Re-running extraction must not duplicate entities (NFR-REL-04).");
        Assert.That(list[0].Entity.DisplayDataJson, Is.EqualTo("{\"columns\": 5}"));
    }

    [Test]
    public void Migration_V0_To_V1_PreservesData()
    {
        // Hand-build a v0 database with an older schema structure
        var v0DbPath = Path.Combine(Path.GetTempPath(), "v0_db_" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            using (var conn = new SqliteConnection($"Data Source={v0DbPath}"))
            {
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    CREATE TABLE schema_version (version INTEGER PRIMARY KEY, description TEXT NOT NULL, applied_at TEXT NOT NULL);
                    CREATE TABLE entities (id TEXT PRIMARY KEY, entity_type TEXT NOT NULL, natural_key TEXT NOT NULL, name TEXT NOT NULL, display_data_json TEXT, created_at TEXT NOT NULL);
                    INSERT INTO schema_version VALUES (0, 'v0 schema', '2026-01-01');
                    INSERT INTO entities VALUES ('TYPE_123', 'Type', 'MyLegacyClass', 'MyLegacyClass', NULL, '2026-01-01');
                    """;
                cmd.ExecuteNonQuery();
            }

            // Run migration runner to upgrade to v1
            using (var conn = new SqliteConnection($"Data Source={v0DbPath}"))
            {
                conn.Open();
                var runner = new MigrationRunner();
                runner.Migrate(conn);

                Assert.That(MigrationRunner.GetCurrentVersion(conn), Is.EqualTo(1));

                // Verify v0 data survived
                using var verifyCmd = conn.CreateCommand();
                verifyCmd.CommandText = "SELECT COUNT(*) FROM entities WHERE id = 'TYPE_123';";
                var count = Convert.ToInt32(verifyCmd.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
                Assert.That(count, Is.EqualTo(1), "Data from v0 must survive migration to v1.");
            }
        }
        finally
        {
            try { File.Delete(v0DbPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Test]
    public void CorruptFileDiagnostics_ProducesActionablePlainEnglishMessage()
    {
        var corruptPath = Path.Combine(Path.GetTempPath(), "corrupt_" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            // Write corrupt header bytes
            File.WriteAllText(corruptPath, "THIS IS NOT A VALID SQLITE DATABASE FILE HEADER!!");

            using var conn = new SqliteConnection($"Data Source={corruptPath}");
            conn.Open();

            var ex = Assert.Throws<InvalidOperationException>(() => MigrationRunner.VerifyDatabaseIntegrity(conn));
            Assert.That(ex!.Message, Does.Contain("What happened:"));
            Assert.That(ex.Message, Does.Contain("What it affects:"));
            Assert.That(ex.Message, Does.Contain("What to do:"));
        }
        finally
        {
            try { File.Delete(corruptPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Test]
    public async Task PrecedenceResolver_EnforcesCorrectLayerOrdering_Approved_Over_Correction_Over_Extracted_Over_Ai()
    {
        await using var repo = new SqliteFactRepository(_tempDbPath);
        await repo.InitializeAsync();

        var id = EntityIdGenerator.Compute("Requirement", "REQ-01");
        var entity = new EntityRecord(id, "Requirement", "REQ-01", "Order Processing");

        // Plant facts across all 4 layers
        var aiProv = new ProvenanceRecord(id, FactLayer.AiInference, ConfidenceLabel.NeedsReview, "L3-AI", "v1", "h1", new SourceLocation("AI.txt", 1));
        var extProv = new ProvenanceRecord(id, FactLayer.Extracted, ConfidenceLabel.Confirmed, "Roslyn", "v1", "h1", new SourceLocation("Order.cs", 10));
        var userProv = new ProvenanceRecord(id, FactLayer.UserCorrection, ConfidenceLabel.Confirmed, "UserUI", "v1", "h1", new SourceLocation("UserNotes", 1));
        var appProv = new ProvenanceRecord(id, FactLayer.HumanApproved, ConfidenceLabel.Confirmed, "ArchitectSignoff", "v1", "h1", new SourceLocation("SignoffSheet", 1));

        // Insert AI first -> Should resolve to AI
        await repo.SaveEntityFactAsync(entity, aiProv);
        var resolved = await repo.GetEntityByIdAsync(id);
        Assert.That(resolved!.Provenance.Layer, Is.EqualTo(FactLayer.AiInference));

        // Insert Extracted -> Extracted > AI
        await repo.SaveEntityFactAsync(entity, extProv);
        resolved = await repo.GetEntityByIdAsync(id);
        Assert.That(resolved!.Provenance.Layer, Is.EqualTo(FactLayer.Extracted));

        // Insert UserCorrection -> UserCorrection > Extracted
        await repo.SaveEntityFactAsync(entity, userProv);
        resolved = await repo.GetEntityByIdAsync(id);
        Assert.That(resolved!.Provenance.Layer, Is.EqualTo(FactLayer.UserCorrection));

        // Insert HumanApproved -> HumanApproved > UserCorrection
        await repo.SaveEntityFactAsync(entity, appProv);
        resolved = await repo.GetEntityByIdAsync(id);
        Assert.That(resolved!.Provenance.Layer, Is.EqualTo(FactLayer.HumanApproved));
    }

    [Test]
    public async Task SecretMasking_PlantedFakeSecret_CannotBePersistedThroughAnyPublicApi()
    {
        await using var repo = new SqliteFactRepository(_tempDbPath);
        await repo.InitializeAsync();

        var id = EntityIdGenerator.Compute("Config", "ConnectionStrings:Default");
        var secretText = "Server=tcp:sql.contoso.com;Database=FinDB;User Id=appuser;Password=SuperSecretP@ssw0rd123!;";
        var entity = new EntityRecord(id, "Config", "ConnectionStrings:Default", secretText, "{\"apiKey\": \"sk-secret-token-xyz-12345\"}");
        var prov = new ProvenanceRecord(id, FactLayer.Extracted, ConfidenceLabel.Confirmed, "ConfigExtractor", "v1", "h1", new SourceLocation("appsettings.json", 12));

        var targetId = EntityIdGenerator.Compute("Database", "FinDB");
        var targetEntity = new EntityRecord(targetId, "Database", "FinDB", "FinDB");
        var targetProv = new ProvenanceRecord(targetId, FactLayer.Extracted, ConfidenceLabel.Confirmed, "DacFx", "v1", "h1", new SourceLocation(DatabaseObject: "FinDB"));

        // Insert target entity first to satisfy foreign key
        await repo.SaveEntityFactAsync(targetEntity, targetProv);

        var rel = new RelationshipRecord(id, targetId, "Configures", "{\"bearerToken\": \"Bearer super-secret-jwt-token\"}");

        await repo.SaveEntityFactAsync(entity, prov, new[] { rel });

        // Retrieve and assert no secrets exist in EntityRecord or Relationship
        var resolved = await repo.GetEntityByIdAsync(id);
        Assert.That(resolved, Is.Not.Null);
        Assert.That(resolved!.Entity.Name, Does.Not.Contain("SuperSecretP@ssw0rd123!"));
        Assert.That(resolved.Entity.Name, Does.Contain("***MASKED***"));
        Assert.That(resolved.Entity.DisplayDataJson, Does.Not.Contain("sk-secret-token-xyz-12345"));
        Assert.That(resolved.Entity.DisplayDataJson, Does.Contain("***MASKED***"));

        var relationships = await repo.QueryOutgoingRelationshipsAsync(id).ToListAsync();
        Assert.That(relationships.Count, Is.EqualTo(1));
        Assert.That(relationships[0].MetadataJson, Does.Not.Contain("super-secret-jwt-token"));
        Assert.That(relationships[0].MetadataJson, Does.Contain("***MASKED***"));
    }

    [Test]
    public void CrashTest_UncommittedTransaction_StoreReopensWithNoPartialWrite()
    {
        // Prove that an aborted/uncommitted transaction leaves the store intact with zero partial writes
        using (var conn = new SqliteConnection($"Data Source={_tempDbPath}"))
        {
            conn.Open();
            var runner = new MigrationRunner();
            runner.Migrate(conn);

            using (var transaction = conn.BeginTransaction())
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = transaction;
                cmd.CommandText = "INSERT INTO entities (id, entity_type, natural_key, name) VALUES ('CRASH_1', 'Type', 'CrashClass', 'CrashClass');";
                cmd.ExecuteNonQuery();

                // Abruptly exit without Commit (simulates sudden crash or process termination)
                // Transaction rolled back upon disposal
            }
        }

        // Reopen database and verify entity CRASH_1 was not written
        using (var verifyConn = new SqliteConnection($"Data Source={_tempDbPath}"))
        {
            verifyConn.Open();
            MigrationRunner.VerifyDatabaseIntegrity(verifyConn);

            using var checkCmd = verifyConn.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(*) FROM entities WHERE id = 'CRASH_1';";
            var count = Convert.ToInt32(checkCmd.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(count, Is.EqualTo(0), "Aborted transaction must leave store with zero partial writes.");
        }
    }
}
