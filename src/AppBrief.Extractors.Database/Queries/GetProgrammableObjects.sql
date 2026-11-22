SELECT 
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
ORDER BY s.name, o.name;
