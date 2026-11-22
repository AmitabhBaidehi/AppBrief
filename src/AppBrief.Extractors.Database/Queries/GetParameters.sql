SELECT 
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
ORDER BY s.name, o.name, p.parameter_id;
