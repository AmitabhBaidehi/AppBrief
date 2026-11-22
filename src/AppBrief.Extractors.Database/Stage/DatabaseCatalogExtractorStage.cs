using System.Text.Json;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Security;
using AppBrief.Extractors.Database.Catalog;

namespace AppBrief.Extractors.Database.Stage;

/// <summary>
/// Pipeline stage that extracts SQL Server catalog metadata into the Fact Store (FR-DB-01, FR-DB-02, FR-FAC-08).
/// Employs stable unit keys per schema and object group to support pause/resume/crash-resume without duplication.
/// </summary>
public sealed class DatabaseCatalogExtractorStage : IWorkUnitStage, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private readonly ICatalogDataSource _dataSource;
    private readonly IFactStore _factStore;
    private readonly string _serverName;
    private readonly string _databaseName;
    private readonly string _runVersion;
    private readonly bool _includePartitionStats;

    private DatabaseCatalogSnapshot? _cachedSnapshot;
    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private long _maskedSecretsCount;

    public string Name => "extractors.database.catalog";
    public PipelineLayer Layer => PipelineLayer.L1FactExtraction;
    public long MaskedSecretsCount => Interlocked.Read(ref _maskedSecretsCount);

    public DatabaseCatalogExtractorStage(
        ICatalogDataSource dataSource,
        IFactStore factStore,
        string serverName,
        string databaseName,
        string runVersion = "1.0",
        bool includePartitionStats = false)
    {
        _dataSource = dataSource ?? throw new ArgumentNullException(nameof(dataSource));
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _serverName = serverName ?? throw new ArgumentNullException(nameof(serverName));
        _databaseName = databaseName ?? throw new ArgumentNullException(nameof(databaseName));
        _runVersion = runVersion ?? "1.0";
        _includePartitionStats = includePartitionStats;
    }

    public void Dispose()
    {
        _loadLock.Dispose();
    }

    public ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(WorkStatus.Done);
    }

    public async ValueTask<IReadOnlyList<string>> GetWorkUnitsAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = await EnsureSnapshotLoadedAsync(cancellationToken).ConfigureAwait(false);
        var unitKeys = new List<string>();

        // Global unit for server/database roles and permissions
        unitKeys.Add("catalog.roles_and_permissions");

        var schemas = snapshot.Schemas.OrderBy(s => s.SchemaName, StringComparer.Ordinal).ToList();

        // 1. All tables across all schemas first so all table entities exist in the Fact Store before relationships
        foreach (var schema in schemas)
        {
            unitKeys.Add($"schema.{schema.SchemaName}.tables");
        }

        // 2. Table relationships (foreign keys) after all tables have been stored
        foreach (var schema in schemas)
        {
            unitKeys.Add($"schema.{schema.SchemaName}.foreign_keys");
        }

        // 3. Views, procedures, functions, triggers
        foreach (var schema in schemas)
        {
            unitKeys.Add($"schema.{schema.SchemaName}.views");
            unitKeys.Add($"schema.{schema.SchemaName}.procedures");
            unitKeys.Add($"schema.{schema.SchemaName}.functions");
            unitKeys.Add($"schema.{schema.SchemaName}.triggers");
        }

        return unitKeys;
    }

    public async ValueTask<WorkUnitResult> ExecuteUnitAsync(
        string unitKey,
        IRunProgressReporter progress,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitKey);

        var snapshot = await EnsureSnapshotLoadedAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (string.Equals(unitKey, "catalog.roles_and_permissions", StringComparison.Ordinal))
            {
                await ExtractRolesAndPermissionsAsync(snapshot, progress, cancellationToken).ConfigureAwait(false);
                return new WorkUnitResult(unitKey, WorkStatus.Done);
            }

            var parts = unitKey.Split('.');
            if (parts.Length == 3 && parts[0] == "schema")
            {
                var schemaName = parts[1];
                var category = parts[2];

                switch (category)
                {
                    case "tables":
                        await ExtractTablesAsync(snapshot, schemaName, progress, cancellationToken).ConfigureAwait(false);
                        break;
                    case "foreign_keys":
                        await ExtractForeignKeysAsync(snapshot, schemaName, progress, cancellationToken).ConfigureAwait(false);
                        break;
                    case "views":
                        await ExtractProgrammableObjectsAsync(snapshot, schemaName, "VIEW", progress, cancellationToken).ConfigureAwait(false);
                        break;
                    case "procedures":
                        await ExtractProgrammableObjectsAsync(snapshot, schemaName, "SQL_STORED_PROCEDURE", progress, cancellationToken).ConfigureAwait(false);
                        break;
                    case "functions":
                        await ExtractFunctionsAsync(snapshot, schemaName, progress, cancellationToken).ConfigureAwait(false);
                        break;
                    case "triggers":
                        await ExtractProgrammableObjectsAsync(snapshot, schemaName, "SQL_TRIGGER", progress, cancellationToken).ConfigureAwait(false);
                        break;
                    default:
                        return new WorkUnitResult(unitKey, WorkStatus.Skipped, $"Unknown category '{category}'");
                }

                return new WorkUnitResult(unitKey, WorkStatus.Done);
            }

            return new WorkUnitResult(unitKey, WorkStatus.Skipped, $"Unrecognized unit key format '{unitKey}'");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or FactStoreException)
        {
            var maskedEx = SecretMasker.Mask(ex.Message);
            return new WorkUnitResult(unitKey, WorkStatus.Failed, maskedEx);
        }
    }

    private async ValueTask<DatabaseCatalogSnapshot> EnsureSnapshotLoadedAsync(CancellationToken cancellationToken)
    {
        if (_cachedSnapshot != null) return _cachedSnapshot;

        await _loadLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _cachedSnapshot ??= await _dataSource.LoadCatalogSnapshotAsync(_includePartitionStats, cancellationToken).ConfigureAwait(false);
            return _cachedSnapshot;
        }
        finally
        {
            _loadLock.Release();
        }
    }

    private async ValueTask ExtractRolesAndPermissionsAsync(
        DatabaseCatalogSnapshot snapshot,
        IRunProgressReporter progress,
        CancellationToken cancellationToken)
    {
        var facts = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();

        // 1. Roles
        var roleGroups = snapshot.RolesAndMembers
            .GroupBy(r => r.RoleName)
            .OrderBy(g => g.Key, StringComparer.Ordinal);

        foreach (var rg in roleGroups)
        {
            var roleName = rg.Key;
            var members = rg.Where(m => !string.IsNullOrEmpty(m.MemberName)).Select(m => m.MemberName!).ToList();

            var naturalKey = $"{_databaseName}:{roleName}";
            var id = EntityIdGenerator.Compute("Role", naturalKey);

            var displayData = JsonSerializer.Serialize(new
            {
                RoleName = roleName,
                Members = members
            }, JsonOptions);

            var fact = new Fact(
                Id: id,
                Type: EntityType.Role,
                NaturalKey: naturalKey,
                Name: roleName,
                Kind: FactKind.Extracted,
                Confidence: Confidence.Confirmed,
                Location: new SourceLocation(DatabaseObject: $"{_databaseName}.sys.database_principals.{roleName}"),
                ExtractionMethod: "SqlServerCatalogExtractor",
                RunVersion: _runVersion,
                SourceHash: string.Empty,
                DisplayDataJson: displayData);

            facts.Add((fact, null));
        }

        // 2. Object Permissions
        var permGroups = snapshot.ObjectPermissions
            .GroupBy(p => p.GranteeName)
            .OrderBy(g => g.Key, StringComparer.Ordinal);

        foreach (var pg in permGroups)
        {
            var grantee = pg.Key;
            var perms = pg.Select(p => new
            {
                p.PermissionName,
                p.PermissionState,
                p.PermissionClass,
                Target = string.IsNullOrEmpty(p.SchemaName) ? p.ObjectName : $"{p.SchemaName}.{p.ObjectName}"
            }).ToList();

            var naturalKey = $"{_databaseName}:Permissions:{grantee}";
            var id = EntityIdGenerator.Compute("Rule", naturalKey);

            var displayData = JsonSerializer.Serialize(new
            {
                Grantee = grantee,
                Permissions = perms
            }, JsonOptions);

            var fact = new Fact(
                Id: id,
                Type: EntityType.Rule,
                NaturalKey: naturalKey,
                Name: $"Permissions:{grantee}",
                Kind: FactKind.Extracted,
                Confidence: Confidence.Confirmed,
                Location: new SourceLocation(DatabaseObject: $"{_databaseName}.sys.database_permissions.{grantee}"),
                ExtractionMethod: "SqlServerCatalogExtractor",
                RunVersion: _runVersion,
                SourceHash: string.Empty,
                DisplayDataJson: displayData);

            facts.Add((fact, null));
        }

        if (facts.Count > 0)
        {
            await _factStore.SaveBatchAsync(facts, cancellationToken).ConfigureAwait(false);
        }
    }

    private async ValueTask ExtractTablesAsync(
        DatabaseCatalogSnapshot snapshot,
        string schemaName,
        IRunProgressReporter progress,
        CancellationToken cancellationToken)
    {
        var tables = snapshot.Tables
            .Where(t => string.Equals(t.SchemaName, schemaName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t.TableName, StringComparer.Ordinal)
            .ToList();

        var facts = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();

        foreach (var tbl in tables)
        {
            var fullName = $"{tbl.SchemaName}.{tbl.TableName}";

            var naturalKey = $"{_databaseName}:{fullName}";
            var tableId = EntityIdGenerator.Compute("Table", naturalKey);

            // Columns for table
            var tblCols = snapshot.Columns
                .Where(c => c.ObjectId == tbl.ObjectId)
                .OrderBy(c => c.ColumnId)
                .Select(c => new
                {
                    c.ColumnName,
                    c.DataTypeName,
                    c.MaxLength,
                    c.Precision,
                    c.Scale,
                    c.IsNullable,
                    c.IsIdentity,
                    c.IsComputed,
                    ComputedDefinition = MaskSecret(c.ComputedDefinition),
                    c.IsComputedPersisted,
                    DefaultDefinition = MaskSecret(c.DefaultDefinition)
                })
                .ToList();

            // Primary Key & Indexes
            var tblIndexes = snapshot.Indexes
                .Where(i => i.ObjectId == tbl.ObjectId)
                .GroupBy(i => i.IndexId)
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var first = g.First();
                    return new
                    {
                        first.IndexName,
                        first.IndexType,
                        first.IsUnique,
                        first.IsPrimaryKey,
                        first.IsUniqueConstraint,
                        Columns = g.OrderBy(col => col.KeyOrdinal).Select(col => col.ColumnName).ToList(),
                        IncludedColumns = g.Where(col => col.IsIncludedColumn).Select(col => col.ColumnName).ToList()
                    };
                })
                .ToList();

            // Foreign Keys
            var tblFks = snapshot.ForeignKeys
                .Where(fk => string.Equals(fk.ParentSchema, tbl.SchemaName, StringComparison.OrdinalIgnoreCase) &&
                             string.Equals(fk.ParentTable, tbl.TableName, StringComparison.OrdinalIgnoreCase))
                .GroupBy(fk => fk.ForeignKeyId)
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var first = g.First();
                    return new
                    {
                        first.ForeignKeyName,
                        ReferencedTable = $"{first.ReferencedSchema}.{first.ReferencedTable}",
                        Columns = g.OrderBy(c => c.Ordinal).Select(c => c.ParentColumn).ToList(),
                        ReferencedColumns = g.OrderBy(c => c.Ordinal).Select(c => c.ReferencedColumn).ToList(),
                        first.DeleteAction,
                        first.UpdateAction
                    };
                })
                .ToList();

            // Check Constraints
            var tblChecks = snapshot.CheckConstraints
                .Where(ck => ck.SchemaName == tbl.SchemaName && ck.TableName == tbl.TableName)
                .OrderBy(ck => ck.CheckConstraintName, StringComparer.Ordinal)
                .Select(ck => new
                {
                    ck.CheckConstraintName,
                    Definition = MaskSecret(ck.Definition)
                })
                .ToList();

            // Extended Property description
            var descProp = snapshot.ExtendedProperties.FirstOrDefault(ep =>
                ep.ClassDesc == "OBJECT_OR_COLUMN" &&
                ep.MinorId == 0 &&
                string.Equals(ep.SchemaName, tbl.SchemaName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(ep.ObjectName, tbl.TableName, StringComparison.OrdinalIgnoreCase));

            var description = MaskSecret(descProp?.PropertyValue);

            // Optional Partition Stats
            var partStat = snapshot.PartitionStats?.FirstOrDefault(ps =>
                string.Equals(ps.SchemaName, tbl.SchemaName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(ps.TableName, tbl.TableName, StringComparison.OrdinalIgnoreCase));

            var displayData = JsonSerializer.Serialize(new
            {
                Schema = tbl.SchemaName,
                Table = tbl.TableName,
                tbl.HasPrimaryKey,
                Description = description,
                Columns = tblCols,
                Indexes = tblIndexes,
                ForeignKeys = tblFks,
                CheckConstraints = tblChecks,
                PartitionStats = partStat != null ? new { partStat.RowCounts, partStat.TotalSpaceKb } : null
            }, JsonOptions);

            var tableFact = new Fact(
                Id: tableId,
                Type: EntityType.Table,
                NaturalKey: naturalKey,
                Name: fullName,
                Kind: FactKind.Extracted,
                Confidence: Confidence.Confirmed,
                Location: new SourceLocation(DatabaseObject: $"{_databaseName}.{fullName}"),
                ExtractionMethod: "SqlServerCatalogExtractor",
                RunVersion: _runVersion,
                SourceHash: string.Empty,
                DisplayDataJson: displayData);

            facts.Add((tableFact, null));
        }

        if (facts.Count > 0)
        {
            await _factStore.SaveBatchAsync(facts, cancellationToken).ConfigureAwait(false);
        }
    }

    private async ValueTask ExtractForeignKeysAsync(
        DatabaseCatalogSnapshot snapshot,
        string schemaName,
        IRunProgressReporter progress,
        CancellationToken cancellationToken)
    {
        var tables = snapshot.Tables
            .Where(t => string.Equals(t.SchemaName, schemaName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t.TableName, StringComparer.Ordinal)
            .ToList();

        var batch = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();

        foreach (var tbl in tables)
        {
            var fullName = $"{tbl.SchemaName}.{tbl.TableName}";
            var naturalKey = $"{_databaseName}:{fullName}";
            var tableId = EntityIdGenerator.Compute("Table", naturalKey);

            var tblFks = snapshot.ForeignKeys
                .Where(fk => string.Equals(fk.ParentSchema, tbl.SchemaName, StringComparison.OrdinalIgnoreCase) &&
                             string.Equals(fk.ParentTable, tbl.TableName, StringComparison.OrdinalIgnoreCase))
                .GroupBy(fk => fk.ForeignKeyId)
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var first = g.First();
                    return new
                    {
                        first.ForeignKeyName,
                        ReferencedTable = $"{first.ReferencedSchema}.{first.ReferencedTable}",
                        Columns = g.OrderBy(c => c.Ordinal).Select(c => c.ParentColumn).ToList(),
                        ReferencedColumns = g.OrderBy(c => c.Ordinal).Select(c => c.ReferencedColumn).ToList(),
                        first.DeleteAction,
                        first.UpdateAction
                    };
                })
                .ToList();

            var relationships = new List<Relationship>();
            foreach (var fk in tblFks)
            {
                var targetKey = $"{_databaseName}:{fk.ReferencedTable}";
                var targetId = EntityIdGenerator.Compute("Table", targetKey);

                relationships.Add(new Relationship(
                    SourceId: tableId,
                    TargetId: targetId,
                    RelationshipType: "ReferencesTable",
                    MetadataJson: JsonSerializer.Serialize(new { fk.ForeignKeyName, fk.Columns, fk.ReferencedColumns }, JsonOptions),
                    Kind: FactKind.Extracted,
                    Confidence: Confidence.Confirmed,
                    ExtractionMethod: "SqlServerCatalogExtractor",
                    RunVersion: _runVersion,
                    Location: new SourceLocation(DatabaseObject: $"{_databaseName}.{fullName}.{fk.ForeignKeyName}")));
            }

            if (relationships.Count > 0)
            {
                var existingFact = await _factStore.GetFactByIdAsync(tableId, cancellationToken).ConfigureAwait(false);
                if (existingFact != null)
                {
                    batch.Add((existingFact, relationships));
                }
            }
        }

        if (batch.Count > 0)
        {
            await _factStore.SaveBatchAsync(batch, cancellationToken).ConfigureAwait(false);
        }
    }

    private async ValueTask ExtractFunctionsAsync(
        DatabaseCatalogSnapshot snapshot,
        string schemaName,
        IRunProgressReporter progress,
        CancellationToken cancellationToken)
    {
        var funcTypes = new[] { "SQL_SCALAR_FUNCTION", "SQL_INLINE_TABLE_VALUED_FUNCTION", "SQL_TABLE_VALUED_FUNCTION" };
        var funcs = snapshot.ProgrammableObjects
            .Where(p => string.Equals(p.SchemaName, schemaName, StringComparison.OrdinalIgnoreCase) &&
                        funcTypes.Contains(p.ObjectType, StringComparer.OrdinalIgnoreCase))
            .OrderBy(p => p.ObjectName, StringComparer.Ordinal)
            .ToList();

        var facts = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();

        foreach (var fn in funcs)
        {
            var fullName = $"{fn.SchemaName}.{fn.ObjectName}";

            var naturalKey = $"{_databaseName}:{fullName}";
            var id = EntityIdGenerator.Compute("Procedure", naturalKey);

            var (definition, isReadable, reason) = ResolveDefinition(fn);

            var parameters = snapshot.Parameters
                .Where(p => p.ObjectId == fn.ObjectId)
                .OrderBy(p => p.ParameterId)
                .Select(p => new
                {
                    p.ParameterName,
                    p.DataTypeName,
                    p.MaxLength,
                    p.Precision,
                    p.Scale,
                    p.IsOutput,
                    p.HasDefaultValue
                })
                .ToList();

            var displayData = JsonSerializer.Serialize(new
            {
                Schema = fn.SchemaName,
                Function = fn.ObjectName,
                fn.ObjectType,
                IsReadable = isReadable,
                UnreadableReason = reason,
                Definition = definition,
                Parameters = parameters
            }, JsonOptions);

            var fact = new Fact(
                Id: id,
                Type: EntityType.Procedure,
                NaturalKey: naturalKey,
                Name: fullName,
                Kind: FactKind.Extracted,
                Confidence: isReadable ? Confidence.Confirmed : Confidence.NeedsReview,
                Location: new SourceLocation(DatabaseObject: $"{_databaseName}.{fullName}"),
                ExtractionMethod: "SqlServerCatalogExtractor",
                RunVersion: _runVersion,
                SourceHash: string.Empty,
                DisplayDataJson: displayData);

            facts.Add((fact, null));
        }

        if (facts.Count > 0)
        {
            await _factStore.SaveBatchAsync(facts, cancellationToken).ConfigureAwait(false);
        }
    }

    private async ValueTask ExtractProgrammableObjectsAsync(
        DatabaseCatalogSnapshot snapshot,
        string schemaName,
        string objectType,
        IRunProgressReporter progress,
        CancellationToken cancellationToken)
    {
        var objs = snapshot.ProgrammableObjects
            .Where(p => string.Equals(p.SchemaName, schemaName, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(p.ObjectType, objectType, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.ObjectName, StringComparer.Ordinal)
            .ToList();

        var facts = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();
        var entityType = objectType switch
        {
            "VIEW" => EntityType.View,
            _ => EntityType.Procedure
        };

        foreach (var obj in objs)
        {
            var fullName = $"{obj.SchemaName}.{obj.ObjectName}";

            var naturalKey = $"{_databaseName}:{fullName}";
            var id = EntityIdGenerator.Compute(entityType.ToString(), naturalKey);

            var (definition, isReadable, reason) = ResolveDefinition(obj);

            var parameters = snapshot.Parameters
                .Where(p => p.ObjectId == obj.ObjectId)
                .OrderBy(p => p.ParameterId)
                .Select(p => new
                {
                    p.ParameterName,
                    p.DataTypeName,
                    p.MaxLength,
                    p.Precision,
                    p.Scale,
                    p.IsOutput,
                    p.HasDefaultValue
                })
                .ToList();

            var displayData = JsonSerializer.Serialize(new
            {
                Schema = obj.SchemaName,
                Object = obj.ObjectName,
                obj.ObjectType,
                IsReadable = isReadable,
                UnreadableReason = reason,
                Definition = definition,
                Parameters = parameters
            }, JsonOptions);

            var fact = new Fact(
                Id: id,
                Type: entityType,
                NaturalKey: naturalKey,
                Name: fullName,
                Kind: FactKind.Extracted,
                Confidence: isReadable ? Confidence.Confirmed : Confidence.NeedsReview,
                Location: new SourceLocation(DatabaseObject: $"{_databaseName}.{fullName}"),
                ExtractionMethod: "SqlServerCatalogExtractor",
                RunVersion: _runVersion,
                SourceHash: string.Empty,
                DisplayDataJson: displayData);

            facts.Add((fact, null));
        }

        if (facts.Count > 0)
        {
            await _factStore.SaveBatchAsync(facts, cancellationToken).ConfigureAwait(false);
        }
    }

    private (string? Definition, bool IsReadable, string? Reason) ResolveDefinition(ProgrammableObjectModel obj)
    {
        if (obj.IsEncrypted)
        {
            return (null, false, "definition not readable: WITH ENCRYPTION");
        }

        if (obj.IsDefinitionHidden || obj.DefinitionText == null)
        {
            return (null, false, "definition not readable: missing VIEW DEFINITION permission on object");
        }

        return (MaskSecret(obj.DefinitionText), true, null);
    }

    private string? MaskSecret(string? input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        var masked = SecretMasker.Mask(input);
        if (!string.Equals(input, masked, StringComparison.Ordinal))
        {
            Interlocked.Increment(ref _maskedSecretsCount);
        }
        return masked;
    }
}
