namespace AppBrief.Extractors.Database.Catalog;

public sealed record SchemaModel(
    int SchemaId,
    string SchemaName);

public sealed record TableModel(
    int ObjectId,
    string SchemaName,
    string TableName,
    bool HasPrimaryKey);

public sealed record ColumnModel(
    int ObjectId,
    string SchemaName,
    string TableName,
    int ColumnId,
    string ColumnName,
    string DataTypeName,
    short MaxLength,
    byte Precision,
    byte Scale,
    bool IsNullable,
    bool IsIdentity,
    bool IsComputed,
    string? ComputedDefinition,
    bool IsComputedPersisted,
    string? DefaultDefinition);

public sealed record IndexKeyModel(
    int ObjectId,
    string SchemaName,
    string TableName,
    int IndexId,
    string IndexName,
    string IndexType,
    bool IsUnique,
    bool IsPrimaryKey,
    bool IsUniqueConstraint,
    byte KeyOrdinal,
    bool IsIncludedColumn,
    string ColumnName);

public sealed record ForeignKeyModel(
    int ForeignKeyId,
    string ForeignKeyName,
    string ParentSchema,
    string ParentTable,
    string ReferencedSchema,
    string ReferencedTable,
    int Ordinal,
    string ParentColumn,
    string ReferencedColumn,
    string DeleteAction,
    string UpdateAction);

public sealed record CheckConstraintModel(
    int CheckConstraintId,
    string CheckConstraintName,
    string SchemaName,
    string TableName,
    string? Definition);

public sealed record ProgrammableObjectModel(
    int ObjectId,
    string SchemaName,
    string ObjectName,
    string ObjectType,
    string? DefinitionText,
    bool IsDefinitionHidden,
    bool IsEncrypted);

public sealed record ParameterModel(
    int ObjectId,
    string SchemaName,
    string ObjectName,
    int ParameterId,
    string ParameterName,
    string DataTypeName,
    short MaxLength,
    byte Precision,
    byte Scale,
    bool IsOutput,
    bool HasDefaultValue,
    object? DefaultValue);

public sealed record RoleMemberModel(
    int RoleId,
    string RoleName,
    string? MemberName);

public sealed record ObjectPermissionModel(
    string PermissionClass,
    string PermissionName,
    string PermissionState,
    string GranteeName,
    string? SchemaName,
    string? ObjectName);

public sealed record ExtendedPropertyModel(
    string ClassDesc,
    int MajorId,
    int MinorId,
    string? SchemaName,
    string? ObjectName,
    string? ColumnName,
    string PropertyName,
    string PropertyValue);

public sealed record PartitionStatModel(
    string SchemaName,
    string TableName,
    long RowCounts,
    long TotalSpaceKb);

public sealed record DatabaseDependencyModel(
    int ReferencingId,
    string ReferencingSchema,
    string ReferencingObjectName,
    string ReferencingType,
    string? ReferencedServerName,
    string? ReferencedDatabaseName,
    string? ReferencedSchemaName,
    string ReferencedObjectName,
    int? ReferencedId);

public sealed record DatabaseCatalogSnapshot(
    IReadOnlyList<SchemaModel> Schemas,
    IReadOnlyList<TableModel> Tables,
    IReadOnlyList<ColumnModel> Columns,
    IReadOnlyList<IndexKeyModel> Indexes,
    IReadOnlyList<ForeignKeyModel> ForeignKeys,
    IReadOnlyList<CheckConstraintModel> CheckConstraints,
    IReadOnlyList<ProgrammableObjectModel> ProgrammableObjects,
    IReadOnlyList<ParameterModel> Parameters,
    IReadOnlyList<RoleMemberModel> RolesAndMembers,
    IReadOnlyList<ObjectPermissionModel> ObjectPermissions,
    IReadOnlyList<ExtendedPropertyModel> ExtendedProperties,
    IReadOnlyList<PartitionStatModel>? PartitionStats = null,
    IReadOnlyList<DatabaseDependencyModel>? Dependencies = null);
