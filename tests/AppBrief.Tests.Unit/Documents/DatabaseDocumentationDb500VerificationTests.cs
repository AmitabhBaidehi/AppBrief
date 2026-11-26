using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Documents.Exporters;
using AppBrief.Documents.Generators;
using AppBrief.Documents.Model;
using AppBrief.Documents.Validation;
using AppBrief.Documents.Writers;
using AppBrief.Extractors.Database.Catalog;
using AppBrief.Extractors.Database.Stage;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public class DatabaseDocumentationDb500VerificationTests
{
    private string _tempDbPath = null!;
    private string _covDbPath = null!;
    private SqliteFactStore _factStore = null!;
    private SqliteCoverageLedger _coverageLedger = null!;
    private string _fixtureDir = null!;

    [SetUp]
    public async Task SetUp()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"AppBrief_M5_Db500_{Guid.NewGuid():N}.db");
        _factStore = new SqliteFactStore(_tempDbPath);
        await _factStore.InitializeAsync();

        _covDbPath = Path.Combine(Path.GetTempPath(), $"AppBrief_M5_Cov_{Guid.NewGuid():N}.db");
        _coverageLedger = new SqliteCoverageLedger(_covDbPath);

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

        _fixtureDir = Path.Combine(repoRoot!, "tests", "fixtures", "db500");
    }

    [TearDown]
    public async Task TearDown()
    {
        if (_factStore != null)
        {
            await _factStore.DisposeAsync();
        }

        if (_coverageLedger != null)
        {
            await _coverageLedger.DisposeAsync();
        }

        if (File.Exists(_tempDbPath))
        {
            try { File.Delete(_tempDbPath); } catch (IOException) { }
        }
        if (File.Exists(_covDbPath))
        {
            try { File.Delete(_covDbPath); } catch (IOException) { }
        }
    }

    private async Task PopulateDb500StoreAsync()
    {
        var manifestPath = Path.Combine(_fixtureDir, "expected-facts.json");
        var json = await File.ReadAllTextAsync(manifestPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var snapshot = BuildSnapshotFromExpectedFacts(root);
        var fakeSource = new FakeCatalogDataSource(snapshot);

        using var stage = new DatabaseCatalogExtractorStage(fakeSource, _factStore, "Server_Db500", "Db500_Enterprise");
        var units = await stage.GetWorkUnitsAsync();
        var progress = new TestProgressReporter();
        foreach (var unit in units)
        {
            var res = await stage.ExecuteUnitAsync(unit, progress);
            Assert.That(res.Status, Is.EqualTo(WorkStatus.Done), $"Unit {unit} must complete");
        }

        // Populate coverage ledger entries
        foreach (var p in root.GetProperty("procedures").EnumerateArray())
        {
            var name = p.GetProperty("name").GetString()!;
            var schema = p.GetProperty("schema").GetString()!;
            var isDynamic = p.GetProperty("has_dynamic_sql").GetBoolean();
            var isEncrypted = p.GetProperty("is_encrypted").GetBoolean();

            if (isEncrypted)
            {
                await _coverageLedger.RecordEntryAsync(new CoverageEntry($"{schema}.{name}", "StoredProcedure", CoverageItemStatus.Skipped, "WITH ENCRYPTION"));
            }
            else if (isDynamic)
            {
                await _coverageLedger.RecordEntryAsync(new CoverageEntry($"{schema}.{name}", "StoredProcedure", CoverageItemStatus.Unsupported, "Dynamic SQL"));
            }
            else
            {
                await _coverageLedger.RecordEntryAsync(new CoverageEntry($"{schema}.{name}", "StoredProcedure", CoverageItemStatus.Analyzed));
            }
        }
    }

    [Test]
    public async Task Db500_GeneratesAndValidates_DocxAndMarkdown_VerifiesExactCounts_AndNoPlantedSecrets()
    {
        await PopulateDb500StoreAsync();

        var generator = new DatabaseDocumentationGenerator(_factStore, _coverageLedger);

        var sw = Stopwatch.StartNew();
        var doc = await generator.BuildDocumentAsync("EnterpriseDb500", "Db500_Enterprise", "v1.0");
        sw.Stop();
        var modelGenTimeMs = sw.ElapsedMilliseconds;

        // Verify counts against oracle
        // Oracle counts: 500 tables, 60 views, 120 procedures, 30 functions, 40 triggers
        var tableSection = doc.Sections.FirstOrDefault(s => s.Title == "3. Data Dictionary");
        Assert.That(tableSection, Is.Not.Null);

        // Every table has a Table: Heading
        var tableHeadings = tableSection!.Elements.OfType<HeadingElement>().Where(h => h.Text.StartsWith("Table: ", StringComparison.Ordinal)).ToList();
        Assert.That(tableHeadings.Count, Is.EqualTo(500), "AT-02: Dictionary must list every table (500)");

        // Count all columns in tables
        int totalColsInDoc = 0;
        foreach (var tbl in tableSection.Elements.OfType<TableElement>())
        {
            totalColsInDoc += tbl.Rows.Count;
        }
        Assert.That(totalColsInDoc, Is.EqualTo(5217), "Total columns across 500 tables must match expected-facts count (5217)");

        // Check Object Catalog counts
        var catalogSection = doc.Sections.FirstOrDefault(s => s.Title == "4. Object Catalog");
        Assert.That(catalogSection, Is.Not.Null);

        var tblCatalog = catalogSection!.Elements.OfType<TableElement>().FirstOrDefault(t => t.Caption == "Tables Catalog");
        Assert.That(tblCatalog?.Rows.Count, Is.EqualTo(500));

        var viewCatalog = catalogSection.Elements.OfType<TableElement>().FirstOrDefault(t => t.Caption == "Views Catalog");
        Assert.That(viewCatalog?.Rows.Count, Is.EqualTo(60));

        var procCatalog = catalogSection.Elements.OfType<TableElement>().FirstOrDefault(t => t.Caption == "Stored Procedures Catalog");
        Assert.That(procCatalog?.Rows.Count, Is.EqualTo(120));

        var funcCatalog = catalogSection.Elements.OfType<TableElement>().FirstOrDefault(t => t.Caption == "Functions Catalog");
        Assert.That(funcCatalog?.Rows.Count, Is.EqualTo(30));

        var trigCatalog = catalogSection.Elements.OfType<TableElement>().FirstOrDefault(t => t.Caption == "Triggers Catalog");
        Assert.That(trigCatalog?.Rows.Count, Is.EqualTo(40));

        // AT-02 / FR-DB-07: Verify Keys and Indexes section, Dependencies section, and Subject Areas section
        var keysAndIndexesSection = doc.Sections.FirstOrDefault(s => s.Title == "5. Keys and Indexes");
        Assert.That(keysAndIndexesSection, Is.Not.Null, "5. Keys and Indexes section must exist.");
        var fkTable = keysAndIndexesSection!.Elements.OfType<TableElement>().FirstOrDefault(t => t.Caption == "Foreign Key Constraints");
        var idxTable = keysAndIndexesSection.Elements.OfType<TableElement>().FirstOrDefault(t => t.Caption == "Indexes and Primary/Unique Constraints");
        Assert.That(fkTable, Is.Not.Null, "Foreign Key Constraints table must exist.");
        Assert.That(idxTable, Is.Not.Null, "Indexes table must exist.");
        Assert.That(fkTable!.Rows.Count, Is.EqualTo(355), "FK count must match db500 expected-facts (355).");
        Assert.That(idxTable!.Rows.Count, Is.EqualTo(341), "Index count must match db500 expected-facts (341).");

        var dependenciesSection = doc.Sections.FirstOrDefault(s => s.Title == "6. Dependencies");
        Assert.That(dependenciesSection, Is.Not.Null, "6. Dependencies section must exist.");
        var depTable = dependenciesSection!.Elements.OfType<TableElement>().FirstOrDefault(t => t.Caption == "Sample Cross-Object Dependency Edges");
        Assert.That(depTable, Is.Not.Null, "Sample Cross-Object Dependency Edges table must exist.");
        Assert.That(depTable!.Rows.Count, Is.GreaterThan(0), "Dependency edges must be populated from facts.");

        var subjectAreasSection = doc.Sections.FirstOrDefault(s => s.Title == "7. Subject Areas");
        Assert.That(subjectAreasSection, Is.Not.Null, "7. Subject Areas section must exist.");
        var subjectAreaTable = subjectAreasSection!.Elements.OfType<TableElement>().FirstOrDefault(t => t.Caption == "Subject Area Clustering Breakdown");
        Assert.That(subjectAreaTable, Is.Not.Null, "Subject Area Clustering Breakdown table must exist.");
        Assert.That(subjectAreaTable!.Rows.Count, Is.EqualTo(12), "Subject areas count must match db500 schemas (12).");

        // Verify every table appears in exactly one subject area with zero duplicate assignments
        var allAssignedTables = new List<string>();
        foreach (var row in subjectAreaTable.Rows)
        {
            var memberCell = row.Cells[2].Text;
            var members = memberCell.Split(", ", StringSplitOptions.RemoveEmptyEntries);
            allAssignedTables.AddRange(members);
        }
        Assert.That(allAssignedTables.Count, Is.EqualTo(500), "All 500 tables must be assigned across subject areas.");
        Assert.That(allAssignedTables.Distinct().Count(), Is.EqualTo(500), "Every table must appear in exactly one subject area (no duplicates).");

        // FR-DB-07: Verify extended properties priority and 'No description recorded' fallback
        var allTableColumns = tableSection.Elements.OfType<TableElement>().SelectMany(t => t.Rows).ToList();
        var columnsWithDefaultFallback = allTableColumns.Where(r => r.Cells[5].Text == "No description recorded").ToList();
        Assert.That(columnsWithDefaultFallback.Count, Is.EqualTo(5217), "All columns in db500 catalog facts without column-level extended properties must have 'No description recorded' fallback.");

        // Generate Markdown
        using var mdMs = new MemoryStream();
        sw.Restart();
        await MarkdownDocumentWriter.WriteAsync(doc, mdMs);
        sw.Stop();
        var mdGenTimeMs = sw.ElapsedMilliseconds;
        var mdBytes = mdMs.ToArray();
        var mdText = System.Text.Encoding.UTF8.GetString(mdBytes);

        // Generate DOCX
        using var docxMs = new MemoryStream();
        sw.Restart();
        DocxDocumentWriter.Write(doc, docxMs);
        sw.Stop();
        var docxGenTimeMs = sw.ElapsedMilliseconds;
        var docxBytes = docxMs.ToArray();

        // Validate DOCX with OpenXmlValidator
        docxMs.Position = 0;
        var validation = DocxValidator.Validate(docxMs);
        Assert.That(validation.SchemaErrorCount, Is.EqualTo(0), $"DOCX validation failed: {string.Join("; ", validation.SchemaErrors)}");
        Assert.That(validation.IsValid, Is.True);

        // Extract DOCX text from package xml
        var docxText = ExtractDocxText(docxBytes);

        // AT-07 Planted secrets assertion (must be 0 in DOCX and Markdown)
        var secretsPath = Path.Combine(_fixtureDir, "planted-secrets.json");
        var secretsJson = await File.ReadAllTextAsync(secretsPath);
        using var secretsDoc = JsonDocument.Parse(secretsJson);

        var plantedSecrets = new List<string>();
        foreach (var item in secretsDoc.RootElement.EnumerateArray())
        {
            var val = item.GetProperty("secret_value").GetString()!;
            plantedSecrets.Add(val);
        }

        Assert.That(plantedSecrets.Count, Is.EqualTo(6));

        foreach (var sec in plantedSecrets)
        {
            Assert.That(mdText, Does.Not.Contain(sec), $"Secret {sec} found in Markdown output!");
            Assert.That(docxText, Does.Not.Contain(sec), $"Secret {sec} found in DOCX output!");
        }

        // Test output metrics
        await TestContext.Out.WriteLineAsync($"=== DB500 Deliverable Performance Metrics ===");
        await TestContext.Out.WriteLineAsync($"Model Build Time: {modelGenTimeMs} ms");
        await TestContext.Out.WriteLineAsync($"Markdown Generation Time: {mdGenTimeMs} ms | Size: {mdBytes.Length:N0} bytes ({mdBytes.Length / 1024.0:F1} KB)");
        await TestContext.Out.WriteLineAsync($"DOCX Generation Time: {docxGenTimeMs} ms | Size: {docxBytes.Length:N0} bytes ({docxBytes.Length / 1024.0:F1} KB)");
        await TestContext.Out.WriteLineAsync($"Total Objects: 500 tables, 60 views, 120 procs, 30 funcs, 40 triggers | Columns: {totalColsInDoc}");
        await TestContext.Out.WriteLineAsync($"Planted Secrets Found: 0 of 6");
    }

    [Test]
    public async Task Db500_RendersOneErdForEachSubjectArea()
    {
        await PopulateDb500StoreAsync();
        var subjectAreaStage = new DatabaseSubjectAreaStage(_factStore, "Db500_Enterprise");
        Assert.That(await subjectAreaStage.ExecuteAsync(new TestProgressReporter()), Is.EqualTo(WorkStatus.Done));
        var renderer = new RecordingDiagramArtifactService();
        var generator = new DatabaseDocumentationGenerator(_factStore, _coverageLedger, diagramArtifacts: renderer);

        var document = await generator.BuildDocumentAsync("Db500 Project", "Db500_Enterprise");
        var erdSection = document.Sections.Single(section => section.Title == "8. Entity-Relationship Diagrams (ERD)");
        var images = erdSection.Elements.OfType<DiagramImageElement>().ToList();
        var limitations = document.Sections.Single(section => section.Title == "10. Method and limitations");
        var skippedContent = limitations.Elements.OfType<TableElement>().Single(table => table.Caption == "Explicitly Skipped Deliverable Content");

        Assert.That(images, Has.Count.EqualTo(renderer.Graphs.Count));
        Assert.That(skippedContent.Rows.Single().Cells[0].Text, Is.EqualTo("None"),
            "The limitations section must not call the rendered ERDs skipped.");
        Assert.That(renderer.Graphs.Count, Is.GreaterThan(12));
        Assert.That(renderer.Graphs.All(graph => graph.Nodes.Count is > 0 and <= 25), Is.True);
        Assert.That(images.All(image => image.Artifact.AltText.Length > 0), Is.True);

        var sourceTableIds = new List<string>();
        await foreach (var fact in _factStore.QueryByTypeAsync(EntityType.Table))
        {
            sourceTableIds.Add(fact.Id.Value);
        }
        var diagramTableIds = renderer.Graphs
            .Where(graph => graph.Title.Contains("Detail", StringComparison.Ordinal))
            .SelectMany(graph => graph.Nodes)
            .Select(node => node.Id.Value)
            .ToList();
        Assert.That(diagramTableIds, Has.Count.EqualTo(500));
        Assert.That(diagramTableIds.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(500));
        Assert.That(diagramTableIds, Is.EquivalentTo(sourceTableIds));
    }

    private sealed class RecordingDiagramArtifactService : IDiagramArtifactService
    {
        public List<DiagramGraph> Graphs { get; } = [];

        public ValueTask<DiagramImageArtifact> RenderAsync(DiagramGraph graph, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Graphs.Add(graph);
            return ValueTask.FromResult(new DiagramImageArtifact("<svg />", ReadOnlyMemory<byte>.Empty, graph.AltText, 1, 1));
        }
    }

    private static string ExtractDocxText(byte[] docxBytes)
    {
        using var ms = new MemoryStream(docxBytes);
        using var archive = new ZipArchive(ms, ZipArchiveMode.Read);
        var sb = new System.Text.StringBuilder();

        foreach (var entry in archive.Entries)
        {
            if (entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            {
                using var stream = entry.Open();
                using var reader = new StreamReader(stream);
                sb.AppendLine(reader.ReadToEnd());
            }
        }
        return sb.ToString();
    }

    private static DatabaseCatalogSnapshot BuildSnapshotFromExpectedFacts(JsonElement root)
    {
        var schemasList = new List<SchemaModel>();
        int sId = 1;
        foreach (var s in root.GetProperty("schemas").EnumerateArray())
        {
            schemasList.Add(new SchemaModel(sId++, s.GetString()!));
        }

        var tablesList = new List<TableModel>();
        var columnsList = new List<ColumnModel>();
        var indexKeysList = new List<IndexKeyModel>();
        var fksList = new List<ForeignKeyModel>();
        var checksList = new List<CheckConstraintModel>();
        var extPropsList = new List<ExtendedPropertyModel>();

        int tblObjId = 1000;
        int fkId = 5000;

        foreach (var t in root.GetProperty("tables").EnumerateArray())
        {
            var schema = t.GetProperty("schema").GetString()!;
            var name = t.GetProperty("name").GetString()!;
            int curTblId = tblObjId++;

            bool hasPk = false;
            int colId = 1;
            foreach (var c in t.GetProperty("columns").EnumerateArray())
            {
                var colName = c.GetProperty("name").GetString()!;
                var colType = c.GetProperty("type").GetString()!;
                var isNullable = c.GetProperty("nullable").GetBoolean();
                var isId = c.GetProperty("is_identity").GetBoolean();
                var isPk = c.GetProperty("is_pk").GetBoolean();
                var def = c.TryGetProperty("default", out var d) && d.ValueKind != JsonValueKind.Null ? d.GetString() : null;
                var desc = c.TryGetProperty("description", out var ds) && ds.ValueKind != JsonValueKind.Null ? ds.GetString() : null;

                if (isPk) hasPk = true;

                columnsList.Add(new ColumnModel(
                    ObjectId: curTblId,
                    SchemaName: schema,
                    TableName: name,
                    ColumnId: colId++,
                    ColumnName: colName,
                    DataTypeName: colType,
                    MaxLength: 100,
                    Precision: 10,
                    Scale: 0,
                    IsNullable: isNullable,
                    IsIdentity: isId,
                    IsComputed: false,
                    ComputedDefinition: null,
                    IsComputedPersisted: false,
                    DefaultDefinition: def));

                if (!string.IsNullOrEmpty(desc))
                {
                    extPropsList.Add(new ExtendedPropertyModel(
                        ClassDesc: "OBJECT_OR_COLUMN",
                        MajorId: curTblId,
                        MinorId: colId - 1,
                        SchemaName: schema,
                        ObjectName: name,
                        ColumnName: colName,
                        PropertyName: "MS_Description",
                        PropertyValue: desc));
                }
            }

            tablesList.Add(new TableModel(curTblId, schema, name, hasPk));

            // Foreign keys
            if (t.TryGetProperty("foreign_keys", out var fks))
            {
                foreach (var fk in fks.EnumerateArray())
                {
                    var fkName = fk.GetProperty("name").GetString()!;
                    var refSchema = fk.GetProperty("target_schema").GetString()!;
                    var refTable = fk.GetProperty("target_table").GetString()!;
                    var cols = fk.GetProperty("columns").EnumerateArray().Select(x => x.GetString()!).ToList();
                    var targetCols = fk.GetProperty("target_columns").EnumerateArray().Select(x => x.GetString()!).ToList();

                    for (int ord = 0; ord < cols.Count; ord++)
                    {
                        var col = cols[ord];
                        var refCol = ord < targetCols.Count ? targetCols[ord] : col;

                        fksList.Add(new ForeignKeyModel(
                            ForeignKeyId: fkId++,
                            ForeignKeyName: fkName,
                            ParentSchema: schema,
                            ParentTable: name,
                            ReferencedSchema: refSchema,
                            ReferencedTable: refTable,
                            Ordinal: ord + 1,
                            ParentColumn: col,
                            ReferencedColumn: refCol,
                            DeleteAction: "NO_ACTION",
                            UpdateAction: "NO_ACTION"));
                    }
                }
            }

            // Indexes
            if (t.TryGetProperty("indexes", out var idxs))
            {
                int curIdxId = 1;
                foreach (var idx in idxs.EnumerateArray())
                {
                    var idxName = idx.GetProperty("name").GetString()!;
                    var isUnique = idx.GetProperty("is_unique").GetBoolean();
                    var cols = idx.GetProperty("columns").EnumerateArray().Select(x => x.GetString()!).ToList();

                    for (int ord = 0; ord < cols.Count; ord++)
                    {
                        indexKeysList.Add(new IndexKeyModel(
                            ObjectId: curTblId,
                            SchemaName: schema,
                            TableName: name,
                            IndexId: curIdxId,
                            IndexName: idxName,
                            IndexType: "NONCLUSTERED",
                            IsUnique: isUnique,
                            IsPrimaryKey: false,
                            IsUniqueConstraint: false,
                            KeyOrdinal: (byte)(ord + 1),
                            IsIncludedColumn: false,
                            ColumnName: cols[ord]));
                    }
                    curIdxId++;
                }
            }
        }

        // Programmable Objects (Procedures, Views, Functions, Triggers)
        var progList = new List<ProgrammableObjectModel>();
        var paramsList = new List<ParameterModel>();

        int progId = 20000;

        // Views
        foreach (var v in root.GetProperty("views").EnumerateArray())
        {
            var s = v.GetProperty("schema").GetString()!;
            var n = v.GetProperty("name").GetString()!;
            var def = v.GetProperty("definition").GetString()!;
            progList.Add(new ProgrammableObjectModel(progId++, s, n, "VIEW", def, IsDefinitionHidden: false, IsEncrypted: false));
        }

        // Stored Procedures
        foreach (var p in root.GetProperty("procedures").EnumerateArray())
        {
            var s = p.GetProperty("schema").GetString()!;
            var n = p.GetProperty("name").GetString()!;
            var def = p.GetProperty("definition").GetString()!;
            var isEnc = p.GetProperty("is_encrypted").GetBoolean();
            progList.Add(new ProgrammableObjectModel(progId++, s, n, "SQL_STORED_PROCEDURE", isEnc ? null : def, IsDefinitionHidden: false, IsEncrypted: isEnc));
        }

        // Functions
        foreach (var f in root.GetProperty("functions").EnumerateArray())
        {
            var s = f.GetProperty("schema").GetString()!;
            var n = f.GetProperty("name").GetString()!;
            var def = f.GetProperty("definition").GetString()!;
            progList.Add(new ProgrammableObjectModel(progId++, s, n, "SQL_SCALAR_FUNCTION", def, IsDefinitionHidden: false, IsEncrypted: false));
        }

        // Triggers
        foreach (var trg in root.GetProperty("triggers").EnumerateArray())
        {
            var s = trg.GetProperty("schema").GetString()!;
            var n = trg.GetProperty("name").GetString()!;
            var def = trg.GetProperty("definition").GetString()!;
            progList.Add(new ProgrammableObjectModel(progId++, s, n, "SQL_TRIGGER", def, IsDefinitionHidden: false, IsEncrypted: false));
        }

        var rolesList = new List<RoleMemberModel>();
        foreach (var r in root.GetProperty("roles").EnumerateArray())
        {
            rolesList.Add(new RoleMemberModel(1, r.GetString()!, null));
        }

        var permissionsList = new List<ObjectPermissionModel>();
        return new DatabaseCatalogSnapshot(
            Schemas: schemasList,
            Tables: tablesList,
            Columns: columnsList,
            Indexes: indexKeysList,
            ForeignKeys: fksList,
            CheckConstraints: checksList,
            ProgrammableObjects: progList,
            Parameters: paramsList,
            RolesAndMembers: rolesList,
            ObjectPermissions: permissionsList,
            ExtendedProperties: extPropsList,
            PartitionStats: Array.Empty<PartitionStatModel>());
    }

    private sealed class FakeCatalogDataSource : ICatalogDataSource
    {
        private readonly DatabaseCatalogSnapshot _snapshot;
        public FakeCatalogDataSource(DatabaseCatalogSnapshot snapshot) => _snapshot = snapshot;
        public ValueTask<DatabaseCatalogSnapshot> LoadCatalogSnapshotAsync(bool includePartitionStats = false, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(_snapshot);
    }

    private sealed class TestProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
    }
}
