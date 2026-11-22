SELECT 
    s.schema_id AS SchemaId,
    s.name AS SchemaName
FROM sys.schemas s
WHERE s.name NOT IN ('guest', 'sys')
  AND s.schema_id NOT BETWEEN 16384 AND 16393
ORDER BY s.name;
