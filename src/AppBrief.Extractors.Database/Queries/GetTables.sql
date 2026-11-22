SELECT 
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
ORDER BY s.name, t.name;
