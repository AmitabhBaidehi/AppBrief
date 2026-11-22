SELECT 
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
ORDER BY s.name, o.name, c.name;
