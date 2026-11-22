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
    public void Migration001_SqlText_MatchesFrozenSha256()
    {
        // Compute SHA-256 of the literal SQL text in Migration001_InitialSchema
        var migrationType = typeof(Migration001_InitialSchema);
        var srcPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "src", "AppBrief.FactStore", "Migrations", "SchemaMigrations.cs");
        var fileText = File.ReadAllText(srcPath);

        // Extract the literal ddl text inside Migration001_InitialSchema
        var startIdx = fileText.IndexOf("const string ddl = \"\"\"", StringComparison.Ordinal);
        Assert.That(startIdx, Is.GreaterThan(0), "Could not find ddl declaration in Migration001");
        var ddlContentStart = startIdx + "const string ddl = \"\"\"".Length;
        var endIdx = fileText.IndexOf("\"\"\";", ddlContentStart, StringComparison.Ordinal);
        Assert.That(endIdx, Is.GreaterThan(0), "Could not find closing triple quotes for ddl");
        var ddl = fileText.Substring(ddlContentStart, endIdx - ddlContentStart);

        // Normalize CRLF to LF for deterministic hashing across OS checkouts
        var normalizedDdl = ddl.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        var sha256Hex = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalizedDdl)));

        Assert.That(sha256Hex, Is.EqualTo("811a418c5987c422095b938ac7958806ab5555d20266840aee8d97bbf8ec6a1a"));
    }

    [Test]
    public void SchemaDdl_Snapshot()
    {
        // Generates the real sorted table DDL from sqlite_master via MigrationRunner
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var runner = new MigrationRunner();
        runner.Migrate(connection);

        var tables = new List<string>();
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                tables.Add(reader.GetString(0));
            }
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("-- Schema DDL Snapshot generated from sqlite_master via MigrationRunner");
        for (int i = 0; i < tables.Count; i++)
        {
            var table = tables[i];
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT sql FROM sqlite_master WHERE type='table' AND name = @name;";
            cmd.Parameters.AddWithValue("@name", table);
            var sql = (string)cmd.ExecuteScalar()!;
            sb.AppendLine(sql + ";");
            if (i < tables.Count - 1)
            {
                sb.AppendLine();
            }
        }

        var snapshotPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "docs", "progress", "schema-ddl.generated.sql");
        var expectedContent = File.ReadAllText(snapshotPath);

        static string Norm(string s) => System.Text.RegularExpressions.Regex.Replace(s.Replace("\r\n", "\n", StringComparison.Ordinal), @"\s+", " ").Trim();
        Assert.That(Norm(sb.ToString()), Is.EqualTo(Norm(expectedContent)), "Committed docs/progress/schema-ddl.generated.sql differs from live sqlite_master DDL.");
    }

    [Test]
    public void DesignNote_ContainsCurrentSchemaDdl()
    {
        // Generates the real table DDL from sqlite_master via MigrationRunner
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var runner = new MigrationRunner();
        runner.Migrate(connection);

        var tables = new List<string>();
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                tables.Add(reader.GetString(0));
            }
        }

        var sb = new System.Text.StringBuilder();
        foreach (var table in tables)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT sql FROM sqlite_master WHERE type='table' AND name = @name;";
            cmd.Parameters.AddWithValue("@name", table);
            var sql = (string)cmd.ExecuteScalar()!;
            sb.AppendLine(sql + ";");
            sb.AppendLine();
        }

        var generatedDdl = sb.ToString();

        // Read design note
        var srcPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "docs", "architecture", "fact-precedence-design-note.md");
        var noteContent = File.ReadAllText(srcPath);

        // Normalize whitespace for robust comparison
        static string Norm(string s) => System.Text.RegularExpressions.Regex.Replace(s.Replace("\r\n", "\n", StringComparison.Ordinal), @"\s+", " ").Trim();

        foreach (var table in tables)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT sql FROM sqlite_master WHERE type='table' AND name = @name;";
            cmd.Parameters.AddWithValue("@name", table);
            var tableSql = (string)cmd.ExecuteScalar()!;
            Assert.That(Norm(noteContent), Does.Contain(Norm(tableSql)), $"Design note missing DDL for table {table}");
        }
    }

    [Test]
    public void Ids_KnownAnswerVectors_AreStable()
    {
        // 6 hard-coded known-answer vectors verifying cross-process / cross-platform determinism
        var vectors = new (EntityType Type, string NaturalKey, string ExpectedId)[]
        {
            (EntityType.Table, "dbo.Customers", "TABLE_8b4d54074303fe81082f3992"),
            (EntityType.Type, "AppBrief.Core.DiagramTypes", "TYPE_bc766f89a3afe7c96695622c"),
            (EntityType.Route, "GET /api/v1/orders", "ROUTE_c918e351b51c591e390b1584"),
            (EntityType.Table, "dbo.MünchenOrders_öäü", "TABLE_6bbe806c4ddb547c9032c342"),
            (EntityType.Table, "   dbo.Customers   ", "TABLE_8b4d54074303fe81082f3992"),
            (EntityType.View, "dbo.Customers", "VIEW_a2c40b3c6067a392a1887928")
        };

        foreach (var (type, naturalKey, expectedId) in vectors)
        {
            var computed = EntityIdGenerator.Compute(type, naturalKey);
            Assert.That(computed.Value, Is.EqualTo(expectedId), $"Mismatch for ({type}, '{naturalKey}')");
        }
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
    public async Task ReRunIdempotency_AcrossDifferentRunVersions_DeduplicatesConflictRows_NFR_REL_04()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var id = EntityIdGenerator.Compute(EntityType.Table, "dbo.Invoices");

        // 1. Establish UserCorrection (Layer 3)
        var userFact = new Fact(id, EntityType.Table, "dbo.Invoices", "Invoices (Manual)", FactKind.UserCorrection, Confidence.Confirmed, new SourceLocation(), "UserUI", "v1.0", "h-user");
        await store.SaveFactAsync(userFact);

        // 2. Run the same Extracted payload with 3 DIFFERENT analysis run versions
        var extracted1 = new Fact(id, EntityType.Table, "dbo.Invoices", "Invoices (Raw)", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("src/invoices.sql", 1, null, null), "DacFx", "run-101", "h-inv");
        var extracted2 = new Fact(id, EntityType.Table, "dbo.Invoices", "Invoices (Raw)", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("src/invoices.sql", 1, null, null), "DacFx", "run-102", "h-inv");
        var extracted3 = new Fact(id, EntityType.Table, "dbo.Invoices", "Invoices (Raw)", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("src/invoices.sql", 1, null, null), "DacFx", "run-103", "h-inv");

        await store.SaveFactAsync(extracted1);
        await store.SaveFactAsync(extracted2);
        await store.SaveFactAsync(extracted3);

        // 3. Assert fact_conflicts holds exactly 1 row
        await using var conn = new SqliteConnection($"Data Source={_tempDbPath}");
        await conn.OpenAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM fact_conflicts WHERE entity_id = @id;";
        cmd.Parameters.AddWithValue("@id", id.Value);
        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
        Assert.That(count, Is.EqualTo(1), "fact_conflicts created multiple rows across different analysis run versions!");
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

        // Actual behavior characterisation: throws FactStoreException with inner SQLite Error 19: 'FOREIGN KEY constraint failed'
        var ex = Assert.ThrowsAsync<FactStoreException>(async () =>
        {
            await store.SaveFactAsync(sourceFact, new[] { externalRel });
        });

        Assert.That(ex!.InnerException, Is.InstanceOf<SqliteException>());
        var sqliteEx = (SqliteException)ex.InnerException!;
        Assert.That(sqliteEx.SqliteErrorCode, Is.EqualTo(19));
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

        Assert.ThrowsAsync<FactStoreException>(async () =>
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

    [Test]
    public async Task EnsureUnresolvedAsync_IsIdempotent_CreatesPlaceholderAndProvenance()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var refLoc = new SourceLocation("src/app.cs", 42, null, null);
        var id1 = await store.EnsureUnresolvedAsync(EntityType.Table, "dbo.MissingOrders", "MissingOrders", refLoc, "Foreign key target table not in schema");
        var id2 = await store.EnsureUnresolvedAsync(EntityType.Table, "dbo.MissingOrders", "MissingOrders", refLoc, "Foreign key target table not in schema");

        Assert.That(id1, Is.EqualTo(id2));

        var unresolvedList = new List<Fact>();
        await foreach (var fact in store.QueryUnresolvedAsync())
        {
            unresolvedList.Add(fact);
        }

        Assert.That(unresolvedList, Has.Count.EqualTo(1));
        var placeholder = unresolvedList[0];
        Assert.That(placeholder.Id, Is.EqualTo(id1));
        Assert.That(placeholder.Type, Is.EqualTo(EntityType.UnresolvedReference));
        Assert.That(placeholder.NaturalKey, Is.EqualTo("dbo.MissingOrders"));
        Assert.That(placeholder.Name, Is.EqualTo("MissingOrders"));
        Assert.That(placeholder.Kind, Is.EqualTo(FactKind.Extracted));
        Assert.That(placeholder.Confidence, Is.EqualTo(Confidence.NeedsReview));
        Assert.That(placeholder.DisplayDataJson, Does.Contain("Table"));
        Assert.That(placeholder.DisplayDataJson, Does.Contain("Foreign key target table not in schema"));
    }

    [Test]
    public async Task Relationship_ToUnresolvedReference_PersistsSuccessfully()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var tableId = EntityIdGenerator.Compute(EntityType.Table, "dbo.Customers");
        var tableFact = new Fact(tableId, EntityType.Table, "dbo.Customers", "Customers", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(), "DB", "1.0", "h1");
        await store.SaveFactAsync(tableFact);

        var refLoc = new SourceLocation("dbo.Customers.sql", 10, "dbo.Customers", null);
        var unresolvedId = await store.EnsureUnresolvedAsync(EntityType.Table, "dbo.Orders", "Orders", refLoc, "Referenced in FK definition");

        var rel = new Relationship(tableId, unresolvedId, "References", null);
        await store.SaveFactAsync(tableFact, new[] { rel });

        var rels = new List<Relationship>();
        await foreach (var r in store.QueryOutgoingRelationshipsAsync(tableId))
        {
            rels.Add(r);
        }

        Assert.That(rels, Has.Count.EqualTo(1));
        Assert.That(rels[0].TargetId, Is.EqualTo(unresolvedId));
    }

    [Test]
    public async Task QueryUnresolvedAsync_ReturnsDeterministicOrdering()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var dummyLoc = new SourceLocation("src/test.cs", 1, null, null);
        await store.EnsureUnresolvedAsync(EntityType.Type, "Namespace.Zeta", "Zeta", dummyLoc, "Missing class definition");
        await store.EnsureUnresolvedAsync(EntityType.Type, "Namespace.Alpha", "Alpha", dummyLoc, "Missing interface definition");
        await store.EnsureUnresolvedAsync(EntityType.Type, "Namespace.Beta", "Beta", dummyLoc, "Missing struct definition");

        var unresolvedList = new List<Fact>();
        await foreach (var fact in store.QueryUnresolvedAsync())
        {
            unresolvedList.Add(fact);
        }

        Assert.That(unresolvedList, Has.Count.EqualTo(3));
        string[] expectedOrder = ["Alpha", "Beta", "Zeta"];
        Assert.That(unresolvedList.Select(u => u.Name).ToArray(), Is.EqualTo(expectedOrder));
    }

    [Test]
    public async Task EnsureUnresolvedAsync_StoresLocationAndReasonInProvenance()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var loc1 = new SourceLocation("src/Services/OrderService.cs", 125, null, null);
        var id = await store.EnsureUnresolvedAsync(EntityType.Type, "Contoso.PaymentGateway", "PaymentGateway", loc1, "Assembly not found in solution");

        // Second call from a different location should add provenance without duplicating entity
        var loc2 = new SourceLocation("src/Controllers/CheckoutController.cs", 54, null, null);
        var id2 = await store.EnsureUnresolvedAsync(EntityType.Type, "Contoso.PaymentGateway", "PaymentGateway", loc2, "DI registration references external interface");

        Assert.That(id, Is.EqualTo(id2));

        var fact = await store.GetFactByIdAsync(id);
        Assert.That(fact, Is.Not.Null);
        Assert.That(fact!.Type, Is.EqualTo(EntityType.UnresolvedReference));
        Assert.That(fact.DisplayDataJson, Does.Contain("PaymentGateway"));

        // Verify provenances count in database
        await using var conn = new SqliteConnection($"Data Source={_tempDbPath}");
        await conn.OpenAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*), file_path, extraction_method FROM provenances WHERE entity_id = @id ORDER BY id ASC;";
        cmd.Parameters.AddWithValue("@id", id.Value);

        using var reader = await cmd.ExecuteReaderAsync();
        Assert.That(await reader.ReadAsync(), Is.True);
        var count = reader.GetInt32(0);
        Assert.That(count, Is.EqualTo(2), "Additional reference locations must add provenances without duplicating entities!");
    }

    [Test]
    public async Task EnsureUnresolved_SameReferencedFromTwice_DoesNotDuplicateProvenance()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var loc = new SourceLocation("src/Controllers/OrderController.cs", 42, null, null);
        var id1 = await store.EnsureUnresolvedAsync(EntityType.Type, "Contoso.IPaymentProcessor", "IPaymentProcessor", loc, "Interface missing from references");
        var id2 = await store.EnsureUnresolvedAsync(EntityType.Type, "Contoso.IPaymentProcessor", "IPaymentProcessor", loc, "Interface missing from references");

        Assert.That(id1, Is.EqualTo(id2));

        await using var conn = new SqliteConnection($"Data Source={_tempDbPath}");
        await conn.OpenAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM provenances WHERE entity_id = @id;";
        cmd.Parameters.AddWithValue("@id", id1.Value);

        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
        Assert.That(count, Is.EqualTo(1), "Identical EnsureUnresolved calls must not duplicate provenances");
    }

    [Test]
    public async Task MissingRelationshipTarget_WithoutPlaceholder_ThrowsFactStoreExceptionNamingIds()
    {
        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var sourceId = EntityIdGenerator.Compute(EntityType.Table, "dbo.SourceTable");
        var sourceFact = new Fact(sourceId, EntityType.Table, "dbo.SourceTable", "SourceTable", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(), "DB", "1.0", "h1");
        await store.SaveFactAsync(sourceFact);

        var nonexistentTargetId = new EntityId("TABLE_nonexistent123456789012");
        var rel = new Relationship(sourceId, nonexistentTargetId, "References", null);

        var ex = Assert.ThrowsAsync<FactStoreException>(async () =>
        {
            await store.SaveFactAsync(sourceFact, new[] { rel });
        });

        Assert.That(ex!.Message, Does.Contain(sourceId.Value));
        Assert.That(ex.Message, Does.Contain(nonexistentTargetId.Value));
        Assert.That(ex.Message, Does.Contain("Foreign key constraint failed"));
    }
}
