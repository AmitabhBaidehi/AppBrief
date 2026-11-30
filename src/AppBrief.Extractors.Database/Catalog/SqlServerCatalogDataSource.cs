using AppBrief.Extractors.Database.Connection;
using AppBrief.Extractors.Database.Queries;
using Microsoft.Data.SqlClient;

namespace AppBrief.Extractors.Database.Catalog;

/// <summary>
/// Live SQL Server implementation of ICatalogDataSource using ReadOnlyQueryGateway (FR-DB-01, FR-DB-02, FR-DB-08).
/// </summary>
public sealed class SqlServerCatalogDataSource : ICatalogDataSource
{
    private readonly SqlConnectionOptions _options;
    private readonly ReadOnlyQueryGateway _gateway;

    public SqlServerCatalogDataSource(SqlConnectionOptions options, ReadOnlyQueryGateway? gateway = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _gateway = gateway ?? new ReadOnlyQueryGateway();
    }

    public async ValueTask<string> ReadSchemaWatermarkAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = new SqlConnection(_options.BuildConnectionString());
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        using var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetSchemaWatermark", Math.Min(_options.CommandTimeoutSeconds, 5), cancellationToken).ConfigureAwait(false);
        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var count = reader.GetInt32(0);
            var maxModify = await reader.IsDBNullAsync(1, cancellationToken).ConfigureAwait(false) ? string.Empty : reader.GetString(1);
            return $"{_options.Server}|{_options.Database}|{count}|{maxModify}";
        }
        return $"{_options.Server}|{_options.Database}|0|";
    }

    public async ValueTask<DatabaseCatalogSnapshot> LoadCatalogSnapshotAsync(
        bool includePartitionStats = false,
        CancellationToken cancellationToken = default)
    {
        await using var conn = new SqlConnection(_options.BuildConnectionString());
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);

        // 1. Schemas
        var schemas = new List<SchemaModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetSchemas", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                schemas.Add(new SchemaModel(
                    SchemaId: reader.GetInt32(0),
                    SchemaName: reader.GetString(1)));
            }
        }

        // 2. Tables
        var tables = new List<TableModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetTables", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                tables.Add(new TableModel(
                    ObjectId: reader.GetInt32(0),
                    SchemaName: reader.GetString(1),
                    TableName: reader.GetString(2),
                    HasPrimaryKey: reader.GetBoolean(3)));
            }
        }

        // 3. Columns
        var columns = new List<ColumnModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetColumns", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                columns.Add(new ColumnModel(
                    ObjectId: reader.GetInt32(0),
                    SchemaName: reader.GetString(1),
                    TableName: reader.GetString(2),
                    ColumnId: reader.GetInt32(3),
                    ColumnName: reader.GetString(4),
                    DataTypeName: reader.GetString(5),
                    MaxLength: reader.GetInt16(6),
                    Precision: reader.GetByte(7),
                    Scale: reader.GetByte(8),
                    IsNullable: reader.GetBoolean(9),
                    IsIdentity: reader.GetBoolean(10),
                    IsComputed: reader.GetBoolean(11),
                    ComputedDefinition: await reader.IsDBNullAsync(12, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(12),
                    IsComputedPersisted: reader.GetBoolean(13),
                    DefaultDefinition: await reader.IsDBNullAsync(14, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(14)));
            }
        }

        // 4. Indexes & Keys
        var indexes = new List<IndexKeyModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetIndexesAndKeys", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                indexes.Add(new IndexKeyModel(
                    ObjectId: reader.GetInt32(0),
                    SchemaName: reader.GetString(1),
                    TableName: reader.GetString(2),
                    IndexId: reader.GetInt32(3),
                    IndexName: reader.GetString(4),
                    IndexType: reader.GetString(5),
                    IsUnique: reader.GetBoolean(6),
                    IsPrimaryKey: reader.GetBoolean(7),
                    IsUniqueConstraint: reader.GetBoolean(8),
                    KeyOrdinal: reader.GetByte(9),
                    IsIncludedColumn: reader.GetBoolean(10),
                    ColumnName: reader.GetString(11)));
            }
        }

        // 5. Foreign Keys
        var foreignKeys = new List<ForeignKeyModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetForeignKeys", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                foreignKeys.Add(new ForeignKeyModel(
                    ForeignKeyId: reader.GetInt32(0),
                    ForeignKeyName: reader.GetString(1),
                    ParentSchema: reader.GetString(2),
                    ParentTable: reader.GetString(3),
                    ReferencedSchema: reader.GetString(4),
                    ReferencedTable: reader.GetString(5),
                    Ordinal: reader.GetInt32(6),
                    ParentColumn: reader.GetString(7),
                    ReferencedColumn: reader.GetString(8),
                    DeleteAction: reader.GetString(9),
                    UpdateAction: reader.GetString(10)));
            }
        }

        // 6. Check Constraints
        var checkConstraints = new List<CheckConstraintModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetCheckConstraints", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                checkConstraints.Add(new CheckConstraintModel(
                    CheckConstraintId: reader.GetInt32(0),
                    CheckConstraintName: reader.GetString(1),
                    SchemaName: reader.GetString(2),
                    TableName: reader.GetString(3),
                    Definition: await reader.IsDBNullAsync(4, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(4)));
            }
        }

        // 7. Programmable Objects (Views, Procs, Funcs, Triggers)
        var programmable = new List<ProgrammableObjectModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetProgrammableObjects", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                programmable.Add(new ProgrammableObjectModel(
                    ObjectId: reader.GetInt32(0),
                    SchemaName: reader.GetString(1),
                    ObjectName: reader.GetString(2),
                    ObjectType: reader.GetString(3),
                    DefinitionText: await reader.IsDBNullAsync(4, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(4),
                    IsDefinitionHidden: reader.GetBoolean(5),
                    IsEncrypted: reader.GetBoolean(6)));
            }
        }

        // 8. Parameters
        var parameters = new List<ParameterModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetParameters", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                parameters.Add(new ParameterModel(
                    ObjectId: reader.GetInt32(0),
                    SchemaName: reader.GetString(1),
                    ObjectName: reader.GetString(2),
                    ParameterId: reader.GetInt32(3),
                    ParameterName: reader.GetString(4),
                    DataTypeName: reader.GetString(5),
                    MaxLength: reader.GetInt16(6),
                    Precision: reader.GetByte(7),
                    Scale: reader.GetByte(8),
                    IsOutput: reader.GetBoolean(9),
                    HasDefaultValue: reader.GetBoolean(10),
                    DefaultValue: await reader.IsDBNullAsync(11, cancellationToken).ConfigureAwait(false) ? null : reader.GetValue(11)));
            }
        }

        // 9. Roles & Members
        var roles = new List<RoleMemberModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetRolesAndMembers", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                roles.Add(new RoleMemberModel(
                    RoleId: reader.GetInt32(0),
                    RoleName: reader.GetString(1),
                    MemberName: await reader.IsDBNullAsync(2, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(2)));
            }
        }

        // 10. Object Permissions
        var permissions = new List<ObjectPermissionModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetObjectPermissions", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                permissions.Add(new ObjectPermissionModel(
                    PermissionClass: reader.GetString(0),
                    PermissionName: reader.GetString(1),
                    PermissionState: reader.GetString(2),
                    GranteeName: reader.GetString(3),
                    SchemaName: await reader.IsDBNullAsync(4, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(4),
                    ObjectName: await reader.IsDBNullAsync(5, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(5)));
            }
        }

        // 11. Extended Properties (MS_Description)
        var extProps = new List<ExtendedPropertyModel>();
        using (var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetExtendedProperties", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                extProps.Add(new ExtendedPropertyModel(
                    ClassDesc: reader.GetString(0),
                    MajorId: reader.GetInt32(1),
                    MinorId: reader.GetInt32(2),
                    SchemaName: await reader.IsDBNullAsync(3, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(3),
                    ObjectName: await reader.IsDBNullAsync(4, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(4),
                    ColumnName: await reader.IsDBNullAsync(5, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(5),
                    PropertyName: reader.GetString(6),
                    PropertyValue: reader.GetString(7)));
            }
        }

        // 12. Partition Stats (Optional switch)
        List<PartitionStatModel>? partStats = null;
        if (includePartitionStats)
        {
            partStats = new List<PartitionStatModel>();
            using var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetPartitionStats", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                partStats.Add(new PartitionStatModel(
                    SchemaName: reader.GetString(0),
                    TableName: reader.GetString(1),
                    RowCounts: reader.GetInt64(2),
                    TotalSpaceKb: reader.GetInt64(3)));
            }
        }

        // 13. System Dependencies (sys.sql_expression_dependencies)
        var dependencies = new List<DatabaseDependencyModel>();
        try
        {
            using var reader = await _gateway.ExecuteRegisteredReaderAsync(conn, "GetDependencies", _options.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                dependencies.Add(new DatabaseDependencyModel(
                    ReferencingId: reader.GetInt32(0),
                    ReferencingSchema: reader.GetString(1),
                    ReferencingObjectName: reader.GetString(2),
                    ReferencingType: reader.GetString(3),
                    ReferencedServerName: await reader.IsDBNullAsync(4, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(4),
                    ReferencedDatabaseName: await reader.IsDBNullAsync(5, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(5),
                    ReferencedSchemaName: await reader.IsDBNullAsync(6, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(6),
                    ReferencedObjectName: reader.GetString(7),
                    ReferencedId: await reader.IsDBNullAsync(8, cancellationToken).ConfigureAwait(false) ? null : reader.GetInt32(8)));
            }
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 229)
        {
            // If least-privilege user does not have SELECT on sys.sql_expression_dependencies,
            // fall back gracefully: dependency graph is supplemented by TSqlModuleParser AST references.
        }

        return new DatabaseCatalogSnapshot(
            Schemas: schemas,
            Tables: tables,
            Columns: columns,
            Indexes: indexes,
            ForeignKeys: foreignKeys,
            CheckConstraints: checkConstraints,
            ProgrammableObjects: programmable,
            Parameters: parameters,
            RolesAndMembers: roles,
            ObjectPermissions: permissions,
            ExtendedProperties: extProps,
            PartitionStats: partStats,
            Dependencies: dependencies);
    }
}
