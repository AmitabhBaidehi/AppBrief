SELECT 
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
ORDER BY s_from.name, o_from.name, d.referenced_entity_name;
