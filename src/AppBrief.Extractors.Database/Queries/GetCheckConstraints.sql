SELECT 
    ck.object_id AS CheckConstraintId,
    ck.name AS CheckConstraintName,
    s.name AS SchemaName,
    t.name AS TableName,
    ck.definition AS Definition
FROM sys.check_constraints ck
JOIN sys.tables t ON ck.parent_object_id = t.object_id
JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name, ck.name;
