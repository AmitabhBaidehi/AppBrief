using System.Collections.Concurrent;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace AppBrief.Extractors.Database.Queries;

/// <summary>
/// Gateway for executing registered, read-only system catalog queries (FR-INP-08, FR-SEC-03, FR-DB-13).
/// Strictly guarantees that no user data is accessed, and no mutation statements are permitted.
/// </summary>
public sealed class ReadOnlyQueryGateway
{
    private static readonly ConcurrentDictionary<string, string> QueryCache = new();
    private static readonly Assembly AssemblyInstance = typeof(ReadOnlyQueryGateway).Assembly;

    private static readonly Regex ProhibitedKeywordsRegex = new(
        @"\b(INSERT|UPDATE|DELETE|MERGE|DROP|ALTER|CREATE|TRUNCATE|EXEC|EXECUTE)\b|INTO\s+[#\[\w]",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>
    /// Loads and validates a registered SQL query from embedded assembly resources.
    /// </summary>
    public static string GetRegisteredQuery(string queryId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryId);

        return QueryCache.GetOrAdd(queryId, id =>
        {
            var resourceName = $"AppBrief.Extractors.Database.Queries.{id}.sql";
            using var stream = AssemblyInstance.GetManifestResourceStream(resourceName)
                ?? throw new KeyNotFoundException($"Registered query resource '{resourceName}' was not found.");

            using var reader = new StreamReader(stream);
            var sql = reader.ReadToEnd().Trim();

            ValidateReadOnlyQuery(id, sql);
            return sql;
        });
    }

    /// <summary>
    /// Validates that the query adheres to read-only catalog access standards.
    /// </summary>
    public static void ValidateReadOnlyQuery(string queryId, string sql)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        var trimmed = sql.TrimStart();
        if (!trimmed.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("WITH", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Query '{queryId}' must begin with SELECT or WITH.");
        }

        if (ProhibitedKeywordsRegex.IsMatch(sql))
        {
            throw new InvalidOperationException($"Query '{queryId}' contains prohibited mutation keywords or INTO clauses.");
        }

        if (sql.Contains("INFORMATION_SCHEMA", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Query '{queryId}' must not reference INFORMATION_SCHEMA; use sys.* views.");
        }
    }

    /// <summary>
    /// Executes a registered catalog query and returns an open reader.
    /// Honors command timeout and cancellation token.
    /// </summary>
    public async ValueTask<SqlDataReader> ExecuteRegisteredReaderAsync(
        SqlConnection connection,
        string queryId,
        int commandTimeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);

        using var cmd = connection.CreateCommand();
        switch (queryId)
        {
            case "GetSchemas":
                cmd.CommandText = RegisteredSqlStatements.GetSchemas;
                break;
            case "GetTables":
                cmd.CommandText = RegisteredSqlStatements.GetTables;
                break;
            case "GetColumns":
                cmd.CommandText = RegisteredSqlStatements.GetColumns;
                break;
            case "GetIndexesAndKeys":
                cmd.CommandText = RegisteredSqlStatements.GetIndexesAndKeys;
                break;
            case "GetForeignKeys":
                cmd.CommandText = RegisteredSqlStatements.GetForeignKeys;
                break;
            case "GetCheckConstraints":
                cmd.CommandText = RegisteredSqlStatements.GetCheckConstraints;
                break;
            case "GetProgrammableObjects":
                cmd.CommandText = RegisteredSqlStatements.GetProgrammableObjects;
                break;
            case "GetParameters":
                cmd.CommandText = RegisteredSqlStatements.GetParameters;
                break;
            case "GetRolesAndMembers":
                cmd.CommandText = RegisteredSqlStatements.GetRolesAndMembers;
                break;
            case "GetObjectPermissions":
                cmd.CommandText = RegisteredSqlStatements.GetObjectPermissions;
                break;
            case "GetExtendedProperties":
                cmd.CommandText = RegisteredSqlStatements.GetExtendedProperties;
                break;
            case "GetPartitionStats":
                cmd.CommandText = RegisteredSqlStatements.GetPartitionStats;
                break;
            case "GetDependencies":
                cmd.CommandText = RegisteredSqlStatements.GetDependencies;
                break;
            case "GetSchemaWatermark":
                cmd.CommandText = RegisteredSqlStatements.GetSchemaWatermark;
                break;
            default:
                throw new KeyNotFoundException($"Query ID '{queryId}' is not registered.");
        }
        cmd.CommandTimeout = commandTimeoutSeconds;

        // Register cancellation to also cancel server-side command execution
        await using (cancellationToken.Register(() =>
        {
            try
            {
                cmd.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // Command or underlying connection already disposed during cancellation
            }
            catch (SqlException)
            {
                // Server-side network connection closed or already cancelled
            }
        }))
        {
            return await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}

/// <summary>
/// Compile-time constant SQL statements for registered catalog queries to ensure compile-time verification without SQL injection vulnerability (CA2100).
/// </summary>
public static class RegisteredSqlStatements
{
    public const string GetSchemas = @"SELECT 
    s.schema_id AS SchemaId,
    s.name AS SchemaName
FROM sys.schemas s
WHERE s.name NOT IN ('guest', 'sys')
  AND s.schema_id NOT BETWEEN 16384 AND 16393
ORDER BY s.name;";

    public const string GetTables = @"SELECT 
    t.object_id AS ObjectId,
    s.name AS SchemaName,
    t.name AS TableName,
    CAST(CASE WHEN EXISTS (
        SELECT 1 FROM sys.key_constraints kc 
        WHERE kc.parent_object_id = t.object_id AND kc.type = 'PK'
    ) THEN 1 ELSE 0 END AS BIT) AS HasPrimaryKey
FROM sys.tables t
JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name;";

    public const string GetColumns = @"SELECT 
    c.object_id AS ObjectId,
    s.name AS SchemaName,
    t.name AS TableName,
    c.column_id AS ColumnId,
    c.name AS ColumnName,
    tp.name AS DataTypeName,
    c.max_length AS MaxLength,
    c.precision AS [Precision],
    c.scale AS Scale,
    c.is_nullable AS IsNullable,
    c.is_identity AS IsIdentity,
    c.is_computed AS IsComputed,
    cc.definition AS ComputedDefinition,
    CAST(ISNULL(cc.is_persisted, 0) AS BIT) AS IsComputedPersisted,
    dc.definition AS DefaultDefinition
FROM sys.columns c
JOIN sys.tables t ON c.object_id = t.object_id
JOIN sys.schemas s ON t.schema_id = s.schema_id
JOIN sys.types tp ON c.user_type_id = tp.user_type_id
LEFT JOIN sys.computed_columns cc ON c.object_id = cc.object_id AND c.column_id = cc.column_id
LEFT JOIN sys.default_constraints dc ON c.default_object_id = dc.object_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name, c.column_id;";

    public const string GetIndexesAndKeys = @"SELECT 
    i.object_id AS ObjectId,
    s.name AS SchemaName,
    t.name AS TableName,
    i.index_id AS IndexId,
    i.name AS IndexName,
    i.type_desc AS IndexType,
    i.is_unique AS IsUnique,
    i.is_primary_key AS IsPrimaryKey,
    i.is_unique_constraint AS IsUniqueConstraint,
    ic.key_ordinal AS KeyOrdinal,
    ic.is_included_column AS IsIncludedColumn,
    c.name AS ColumnName
FROM sys.indexes i
JOIN sys.tables t ON i.object_id = t.object_id
JOIN sys.schemas s ON t.schema_id = s.schema_id
JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
WHERE t.is_ms_shipped = 0 AND i.type > 0
ORDER BY s.name, t.name, i.index_id, ic.key_ordinal, ic.index_column_id;";

    public const string GetForeignKeys = @"SELECT 
    fk.object_id AS ForeignKeyId,
    fk.name AS ForeignKeyName,
    s_parent.name AS ParentSchema,
    t_parent.name AS ParentTable,
    s_ref.name AS ReferencedSchema,
    t_ref.name AS ReferencedTable,
    fkc.constraint_column_id AS Ordinal,
    c_parent.name AS ParentColumn,
    c_ref.name AS ReferencedColumn,
    fk.delete_referential_action_desc AS DeleteAction,
    fk.update_referential_action_desc AS UpdateAction
FROM sys.foreign_keys fk
JOIN sys.tables t_parent ON fk.parent_object_id = t_parent.object_id
JOIN sys.schemas s_parent ON t_parent.schema_id = s_parent.schema_id
JOIN sys.tables t_ref ON fk.referenced_object_id = t_ref.object_id
JOIN sys.schemas s_ref ON t_ref.schema_id = s_ref.schema_id
JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
JOIN sys.columns c_parent ON fkc.parent_object_id = c_parent.object_id AND fkc.parent_column_id = c_parent.column_id
JOIN sys.columns c_ref ON fkc.referenced_object_id = c_ref.object_id AND fkc.referenced_column_id = c_ref.column_id
WHERE t_parent.is_ms_shipped = 0
ORDER BY s_parent.name, t_parent.name, fk.name, fkc.constraint_column_id;";

    public const string GetCheckConstraints = @"SELECT 
    ck.object_id AS CheckConstraintId,
    ck.name AS CheckConstraintName,
    s.name AS SchemaName,
    t.name AS TableName,
    ck.definition AS Definition
FROM sys.check_constraints ck
JOIN sys.tables t ON ck.parent_object_id = t.object_id
JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name, ck.name;";

    public const string GetProgrammableObjects = @"SELECT 
    o.object_id AS ObjectId,
    s.name AS SchemaName,
    o.name AS ObjectName,
    o.type_desc AS ObjectType,
    m.definition AS DefinitionText,
    CAST(CASE WHEN m.definition IS NULL AND o.type IN ('P', 'V', 'FN', 'IF', 'TF', 'TR') THEN 1 ELSE 0 END AS BIT) AS IsDefinitionHidden,
    CAST(CASE WHEN EXISTS (
        SELECT 1 FROM sys.sql_modules sm 
        WHERE sm.object_id = o.object_id AND (sm.definition IS NULL OR OBJECTPROPERTY(o.object_id, 'IsEncrypted') = 1)
    ) THEN 1 ELSE 0 END AS BIT) AS IsEncrypted
FROM sys.objects o
JOIN sys.schemas s ON o.schema_id = s.schema_id
LEFT JOIN sys.sql_modules m ON o.object_id = m.object_id
WHERE o.is_ms_shipped = 0 
  AND o.type IN ('V', 'P', 'FN', 'IF', 'TF', 'TR')
ORDER BY s.name, o.name;";

    public const string GetParameters = @"SELECT 
    p.object_id AS ObjectId,
    s.name AS SchemaName,
    o.name AS ObjectName,
    p.parameter_id AS ParameterId,
    p.name AS ParameterName,
    tp.name AS DataTypeName,
    p.max_length AS MaxLength,
    p.precision AS [Precision],
    p.scale AS Scale,
    p.is_output AS IsOutput,
    p.has_default_value AS HasDefaultValue,
    p.default_value AS DefaultValue
FROM sys.parameters p
JOIN sys.objects o ON p.object_id = o.object_id
JOIN sys.schemas s ON o.schema_id = s.schema_id
JOIN sys.types tp ON p.user_type_id = tp.user_type_id
WHERE o.is_ms_shipped = 0 AND o.type IN ('P', 'FN', 'IF', 'TF')
ORDER BY s.name, o.name, p.parameter_id;";

    public const string GetRolesAndMembers = @"SELECT 
    r.principal_id AS RoleId,
    r.name AS RoleName,
    m.name AS MemberName
FROM sys.database_principals r
LEFT JOIN sys.database_role_members rm ON r.principal_id = rm.role_principal_id
LEFT JOIN sys.database_principals m ON rm.member_principal_id = m.principal_id
WHERE r.type = 'R' AND r.is_fixed_role = 0 AND r.name NOT IN ('public')
ORDER BY r.name, m.name;";

    public const string GetObjectPermissions = @"SELECT 
    dp.class_desc AS PermissionClass,
    dp.permission_name AS PermissionName,
    dp.state_desc AS PermissionState,
    grantee.name AS GranteeName,
    s.name AS SchemaName,
    o.name AS ObjectName
FROM sys.database_permissions dp
JOIN sys.database_principals grantee ON dp.grantee_principal_id = grantee.principal_id
LEFT JOIN sys.objects o ON dp.major_id = o.object_id
LEFT JOIN sys.schemas s ON o.schema_id = s.schema_id
WHERE grantee.is_fixed_role = 0 AND grantee.name NOT IN ('public')
ORDER BY grantee.name, dp.permission_name, s.name, o.name;";

    public const string GetExtendedProperties = @"SELECT 
    ep.class_desc AS ClassDesc,
    ep.major_id AS MajorId,
    ep.minor_id AS MinorId,
    s.name AS SchemaName,
    o.name AS ObjectName,
    c.name AS ColumnName,
    ep.name AS PropertyName,
    CAST(ep.value AS NVARCHAR(4000)) AS PropertyValue
FROM sys.extended_properties ep
LEFT JOIN sys.objects o ON ep.major_id = o.object_id
LEFT JOIN sys.schemas s ON o.schema_id = s.schema_id
LEFT JOIN sys.columns c ON ep.major_id = c.object_id AND ep.minor_id = c.column_id
WHERE ep.name = 'MS_Description'
  AND (o.is_ms_shipped IS NULL OR o.is_ms_shipped = 0)
ORDER BY s.name, o.name, c.name;";

    public const string GetPartitionStats = @"SELECT 
    s.name AS SchemaName,
    t.name AS TableName,
    SUM(p.rows) AS RowCounts,
    SUM(a.total_pages) * 8 AS TotalSpaceKb
FROM sys.tables t
JOIN sys.schemas s ON t.schema_id = s.schema_id
JOIN sys.indexes i ON t.object_id = i.object_id
JOIN sys.partitions p ON i.object_id = p.object_id AND i.index_id = p.index_id
JOIN sys.allocation_units a ON p.partition_id = a.container_id
WHERE t.is_ms_shipped = 0 AND i.index_id IN (0, 1)
GROUP BY s.name, t.name
ORDER BY s.name, t.name;";

    public const string GetDependencies = @"SELECT 
    d.referencing_id AS ReferencingId,
    s_from.name AS ReferencingSchema,
    o_from.name AS ReferencingObjectName,
    o_from.type_desc AS ReferencingType,
    d.referenced_server_name AS ReferencedServerName,
    d.referenced_database_name AS ReferencedDatabaseName,
    d.referenced_schema_name AS ReferencedSchemaName,
    d.referenced_entity_name AS ReferencedObjectName,
    d.referenced_id AS ReferencedId
FROM sys.sql_expression_dependencies d
JOIN sys.objects o_from ON d.referencing_id = o_from.object_id
JOIN sys.schemas s_from ON o_from.schema_id = s_from.schema_id
WHERE o_from.is_ms_shipped = 0
ORDER BY s_from.name, o_from.name, d.referenced_entity_name;";

    public const string GetSchemaWatermark = @"SELECT
    COUNT(*) AS ObjectCount,
    ISNULL(CONVERT(varchar(33), MAX(modify_date), 127), '') AS MaxModifyDate
FROM sys.objects
WHERE is_ms_shipped = 0;";
}
