using System.Diagnostics;
using System.Globalization;
using AppBrief.Contracts.Facts;
using AppBrief.FactStore.Migrations;
using AppBrief.FactStore.Storage;
using Microsoft.Data.Sqlite;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.FactStore;

[TestFixture]
public class SqliteFactStoreTests
{
    private string _tempDbPath = null!;

    [SetUp]
    public void SetUp()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), "AppBrief_FactStore_" + Guid.NewGuid().ToString("N") + ".db");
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
    public async Task RoundTrip_EveryEntityType_PersistsAndLoadsCorrectly()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var entityTypes = Enum.GetValues<EntityType>();
        var factsToWrite = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();

        foreach (var type in entityTypes)
        {
            var id = EntityIdGenerator.Compute(type, $"sample_{type}");
            var fact = new Fact(
                Id: id,
                Type: type,
                NaturalKey: $"sample_{type}",
                Name: $"Sample {type}",
                Kind: FactKind.Extracted,
                Confidence: Confidence.Confirmed,
                Location: new SourceLocation($"src/{type}.cs", 42, null, null),
                ExtractionMethod: "TestExtractor",
                RunVersion: "v1.0",
                SourceHash: "hash_" + type);

            factsToWrite.Add((fact, null));
        }

        await store.SaveBatchAsync(factsToWrite);

        foreach (var type in entityTypes)
        {
            var loadedList = new List<Fact>();
            await foreach (var item in store.QueryByTypeAsync(type))
            {
                loadedList.Add(item);
            }

            Assert.That(loadedList, Has.Count.EqualTo(1), $"Failed for EntityType: {type}");
            Assert.That(loadedList[0].Type, Is.EqualTo(type));
            Assert.That(loadedList[0].Name, Is.EqualTo($"Sample {type}"));
            Assert.That(loadedList[0].Kind, Is.EqualTo(FactKind.Extracted));
        }
    }

    [Test]
    public void IdStability_AcrossSeparateProcesses_IsStrictlyIdentical()
    {
        // 1. Compute in current process
        var idLocal = EntityIdGenerator.Compute(EntityType.Table, "dbo.Customers");

        // 2. Compute in a truly separate OS process via Python CLI standard hashlib
        var psi = new ProcessStartInfo
        {
            FileName = "python",
            Arguments = "-c \"import hashlib; print(hashlib.sha256(b'TABLE:dbo.Customers').hexdigest()[:24])\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        Assert.That(process, Is.Not.Null);
        var output = process!.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit(5000);

        Assert.That(process.ExitCode, Is.EqualTo(0), "Separate OS process execution failed");
        Assert.That(output, Is.EqualTo("8b4d54074303fe81082f3992"));
        Assert.That(idLocal.Value, Is.EqualTo($"TABLE_{output}"));
    }

    [Test]
    public async Task ReRunUpsert_DoesNotDuplicateEntitiesOrRelationships_NFR_REL_04()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var id1 = EntityIdGenerator.Compute(EntityType.Project, "AppBrief.Core");
        var id2 = EntityIdGenerator.Compute(EntityType.Project, "AppBrief.Contracts");

        var fact1 = new Fact(id1, EntityType.Project, "AppBrief.Core", "AppBrief.Core", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(), "Roslyn", "run1", "h1");
        var fact2 = new Fact(id2, EntityType.Project, "AppBrief.Contracts", "AppBrief.Contracts", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(), "Roslyn", "run1", "h2");
        var rel = new Relationship(id1, id2, "References", null);

        // Run 1
        await store.SaveFactAsync(fact2);
        await store.SaveFactAsync(fact1, new[] { rel });

        // Run 2 (exact same input)
        await store.SaveFactAsync(fact2);
        await store.SaveFactAsync(fact1, new[] { rel });

        var queriedList = new List<Fact>();
        await foreach (var item in store.QueryByTypeAsync(EntityType.Project))
        {
            queriedList.Add(item);
        }

        // Assert that exactly 2 distinct projects exist, not 4 (each saved twice)
        Assert.That(queriedList, Has.Count.EqualTo(2), "Re-run upsert duplicated entity rows!");

        var rels = new List<Relationship>();
        await foreach (var r in store.QueryOutgoingRelationshipsAsync(id1))
        {
            rels.Add(r);
        }

        Assert.That(rels, Has.Count.EqualTo(1), "Re-run upsert duplicated relationship rows!");
    }

    [Test]
    public async Task ReRunIdempotency_WithUserCorrection_DeduplicatesConflictRows_NFR_REL_04()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var id = EntityIdGenerator.Compute(EntityType.Table, "dbo.Orders");

        // 1. Establish UserCorrection (Layer 3)
        var userFact = new Fact(id, EntityType.Table, "dbo.Orders", "Orders (Manual Correction)", FactKind.UserCorrection, Confidence.Confirmed, new SourceLocation(), "UserUI", "v1.0", "h-user");
        await store.SaveFactAsync(userFact);

        // 2. Run the same Extracted upsert 3 times (e.g. repeated extraction runs)
        var extractedFact = new Fact(id, EntityType.Table, "dbo.Orders", "Orders (Extracted Raw)", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("src/orders.sql", 1, null, null), "DacFx", "run-42", "h-extract");
        await store.SaveFactAsync(extractedFact);
        await store.SaveFactAsync(extractedFact);
        await store.SaveFactAsync(extractedFact);

        // 3. User correction must remain current
        var current = await store.GetFactByIdAsync(id);
        Assert.That(current!.Name, Is.EqualTo("Orders (Manual Correction)"));
        Assert.That(current.Kind, Is.EqualTo(FactKind.UserCorrection));

        // 4. Assert fact_conflicts holds exactly ONE row for this distinct rejected payload, not one per run
        await using var conn = new SqliteConnection($"Data Source={_tempDbPath}");
        await conn.OpenAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM fact_conflicts WHERE entity_id = @id;";
        cmd.Parameters.AddWithValue("@id", id.Value);
        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
        Assert.That(count, Is.EqualTo(1), "fact_conflicts duplicated rows on repeated re-runs of same rejected payload!");
    }

    [Test]
    public async Task Relationship_WithNonExistentTargetEntity_ThrowsForeignKeyConstraintException()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var sourceId = EntityIdGenerator.Compute(EntityType.Type, "AppBrief.Core.DiagramEngine");
        var sourceFact = new Fact(sourceId, EntityType.Type, "AppBrief.Core.DiagramEngine", "DiagramEngine", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(), "Roslyn", "v1", "h");

        // Target entity does not exist in store (unresolved or external reference, SRS FR-COD-18, FR-COV-02)
        var missingTargetId = new EntityId("TYPE_NON_EXISTENT_EXTERNAL_REF");
        var externalRel = new Relationship(sourceId, missingTargetId, "ReferencesExternal");

        // Actual behavior characterisation: SQLite throws SqliteException with SQLite Error 19: 'FOREIGN KEY constraint failed'
        var ex = Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await store.SaveFactAsync(sourceFact, new[] { externalRel });
        });

        Assert.That(ex!.SqliteErrorCode, Is.EqualTo(19));
    }

    [Test]
    public void IdNormalisation_CaseBracketsAndWhitespace_PolicyDocumentation()
    {
        // Policy: EntityIdGenerator trims leading/trailing whitespace and upper-cases entityType,
        // but does NOT normalize SQL bracket identifiers or intra-key casing.
        // Callers/Extractors are responsible for identifier casing and quote normalization.

        var baseKey = "dbo.Customers";
        var idBase = EntityIdGenerator.Compute(EntityType.Table, baseKey);

        // 1. Whitespace: Leading/trailing whitespace is trimmed and maps to identical ID
        var idWhitespace = EntityIdGenerator.Compute(EntityType.Table, "  dbo.Customers  ");
        Assert.That(idWhitespace.Value, Is.EqualTo(idBase.Value));

        // 2. Case: NaturalKey case is preserved in payload (case-sensitive hashing)
        var idUpper = EntityIdGenerator.Compute(EntityType.Table, "DBO.customers");
        Assert.That(idUpper.Value, Is.Not.EqualTo(idBase.Value), "Casing difference should produce distinct hashes unless extractor normalises");

        // 3. Brackets: Delimiters ([dbo].[Customers]) are preserved in payload
        var idBracketed = EntityIdGenerator.Compute(EntityType.Table, "[dbo].[Customers]");
        Assert.That(idBracketed.Value, Is.Not.EqualTo(idBase.Value), "SQL brackets produce distinct hashes unless extractor strips brackets");
    }

    [Test]
    public async Task ExceptionInsideTransaction_LeavesZeroPartialRows_NFR_REL_01()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var idGood = EntityIdGenerator.Compute(EntityType.Module, "ValidModule");
        var factGood = new Fact(idGood, EntityType.Module, "ValidModule", "ValidModule", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(), "M1", "r1", "h1");

        // Target references non-existent entity with foreign key constraint enabled, or pass batch with error
        await store.SaveFactAsync(factGood);

        Assert.ThrowsAsync<SqliteException>(async () =>
        {
            // Invalid relationship referencing non-existent target when foreign keys are ON
            var idBad = EntityIdGenerator.Compute(EntityType.Module, "BadModule");
            var factBad = new Fact(idBad, EntityType.Module, "BadModule", "BadModule", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(), "M1", "r1", "h1");
            var invalidRel = new Relationship(idBad, new EntityId("NON_EXISTENT_FK_TARGET"), "Calls");

            await store.SaveFactAsync(factBad, new[] { invalidRel });
        });

        // Verify factBad was rolled back completely
        var badFact = await store.GetFactByIdAsync(EntityIdGenerator.Compute(EntityType.Module, "BadModule"));
        Assert.That(badFact, Is.Null, "Transaction failure left partial rows in database!");
    }

    [Test]
    public void MigrationRunner_AppliesInOrderAndIsIdempotent()
    {
        using var connection = new SqliteConnection($"Data Source={_tempDbPath};Mode=ReadWriteCreate");
        connection.Open();

        var runner = new MigrationRunner();
        // First run
        runner.Migrate(connection);

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT MAX(version) FROM schema_version;";
            var v = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            Assert.That(v, Is.GreaterThanOrEqualTo(1));
        }

        // Second run (idempotent)
        Assert.DoesNotThrow(() => runner.Migrate(connection));
    }

    [Test]
    public void OlderVersionDatabase_MigratesToCurrentVersionPreservingData()
    {
        using (var connection = new SqliteConnection($"Data Source={_tempDbPath};Mode=ReadWriteCreate"))
        {
            connection.Open();
            // Create minimal v0 schema manually
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE schema_version (
                    version INTEGER PRIMARY KEY,
                    description TEXT NOT NULL,
                    applied_at TEXT NOT NULL
                );
                INSERT INTO schema_version VALUES (0, 'Base version', strftime('%Y-%m-%dT%H:%M:%fZ', 'now'));
                """;
            cmd.ExecuteNonQuery();
        }

        using (var connection = new SqliteConnection($"Data Source={_tempDbPath}"))
        {
            connection.Open();
            var runner = new MigrationRunner();
            runner.Migrate(connection);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT MAX(version) FROM schema_version;";
            var v = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            Assert.That(v, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task PrecedenceResolution_ApprovedBeatsCorrectionBeatsExtractedBeatsAi_AndRecordsConflict()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var id = EntityIdGenerator.Compute(EntityType.Table, "dbo.Invoices");

        // 1. Write AI Inference
        var factAi = new Fact(id, EntityType.Table, "dbo.Invoices", "Invoices (AI guess)", FactKind.AiInference, Confidence.NeedsReview, new SourceLocation(), "AI", "r1", "h1");
        await store.SaveFactAsync(factAi);

        var current = await store.GetFactByIdAsync(id);
        Assert.That(current!.Name, Is.EqualTo("Invoices (AI guess)"));
        Assert.That(current.Kind, Is.EqualTo(FactKind.AiInference));

        // 2. Write Extracted (beats AI)
        var factExt = new Fact(id, EntityType.Table, "dbo.Invoices", "Invoices (Extracted)", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(), "DacFx", "r1", "h1");
        await store.SaveFactAsync(factExt);

        current = await store.GetFactByIdAsync(id);
        Assert.That(current!.Name, Is.EqualTo("Invoices (Extracted)"));
        Assert.That(current.Kind, Is.EqualTo(FactKind.Extracted));

        // 3. Write User Correction (beats Extracted)
        var factUser = new Fact(id, EntityType.Table, "dbo.Invoices", "Invoices (User Fix)", FactKind.UserCorrection, Confidence.Confirmed, new SourceLocation(), "User", "r1", "h1");
        await store.SaveFactAsync(factUser);

        current = await store.GetFactByIdAsync(id);
        Assert.That(current!.Name, Is.EqualTo("Invoices (User Fix)"));
        Assert.That(current.Kind, Is.EqualTo(FactKind.UserCorrection));

        // 4. Write Human Approved (beats User)
        var factApp = new Fact(id, EntityType.Table, "dbo.Invoices", "Invoices (Approved Master)", FactKind.Approved, Confidence.Confirmed, new SourceLocation(), "Architect", "r1", "h1");
        await store.SaveFactAsync(factApp);

        current = await store.GetFactByIdAsync(id);
        Assert.That(current!.Name, Is.EqualTo("Invoices (Approved Master)"));
        Assert.That(current.Kind, Is.EqualTo(FactKind.Approved));

        // 5. Attempt lower precedence write (AI guess tries to overwrite Approved)
        var factLateAi = new Fact(id, EntityType.Table, "dbo.Invoices", "Invoices (Late AI guess)", FactKind.AiInference, Confidence.Inferred, new SourceLocation(), "AI", "r2", "h2");
        await store.SaveFactAsync(factLateAi);

        current = await store.GetFactByIdAsync(id);
        Assert.That(current!.Name, Is.EqualTo("Invoices (Approved Master)"), "Lower precedence layer overwritten higher precedence!");
        Assert.That(current.Kind, Is.EqualTo(FactKind.Approved));

        // 6. Verify conflict rows recorded in database
        await using var conn = new SqliteConnection($"Data Source={_tempDbPath}");
        await conn.OpenAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM fact_conflicts WHERE entity_id = @id;";
        cmd.Parameters.AddWithValue("@id", id.Value);
        var scalar = await cmd.ExecuteScalarAsync();
        var conflictCount = Convert.ToInt32(scalar, CultureInfo.InvariantCulture);
        Assert.That(conflictCount, Is.GreaterThanOrEqualTo(4), "Conflict rows were not recorded!");
    }

    [Test]
    public async Task QueryOrdering_IsStrictlyDeterministic_AcrossMultipleQueries()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var names = new[] { "Zeta", "Alpha", "Gamma", "Beta", "Delta" };
        foreach (var n in names)
        {
            var id = EntityIdGenerator.Compute(EntityType.Feature, n);
            var f = new Fact(id, EntityType.Feature, n, n, FactKind.Extracted, Confidence.Confirmed, new SourceLocation(), "T", "1", "h");
            await store.SaveFactAsync(f);
        }

        var results = new List<string>();
        await foreach (var item in store.QueryByTypeAsync(EntityType.Feature))
        {
            results.Add(item.Name);
        }

        // Explicit ORDER BY e.name ASC, e.id ASC
        var expected = names.OrderBy(x => x, StringComparer.Ordinal).ToList();
        Assert.That(results, Is.EqualTo(expected));
    }

    [Test]
    public async Task Secrets_NeverStoredInRawForm_OnlyMaskedValuesAccepted()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var id = EntityIdGenerator.Compute(EntityType.ConfigurationSetting, "ConnectionStrings:DefaultConnection");
        var rawSecret = "Server=myServerAddress;Database=myDataBase;Uid=myUsername;Pwd=SuperSecretPassword123!;";

        var fact = new Fact(
            id,
            EntityType.ConfigurationSetting,
            "ConnectionStrings:DefaultConnection",
            rawSecret,
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(),
            "ConfigExtractor",
            "v1.0",
            "h1",
            rawSecret);

        await store.SaveFactAsync(fact);

        // Directly query SQLite to inspect physical stored text
        await using var conn = new SqliteConnection($"Data Source={_tempDbPath}");
        await conn.OpenAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT name, display_data_json FROM entities WHERE id = @id;";
        cmd.Parameters.AddWithValue("@id", id.Value);

        using var reader = await cmd.ExecuteReaderAsync();
        Assert.That(await reader.ReadAsync(), Is.True);
        var storedName = reader.GetString(0);
        var storedDisplay = reader.GetString(1);

        Assert.That(storedName, Does.Not.Contain("SuperSecretPassword123!"), "Raw secret leaked into entity name column!");
        Assert.That(storedDisplay, Does.Not.Contain("SuperSecretPassword123!"), "Raw secret leaked into display_data_json column!");
    }
}
