SELECT 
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
ORDER BY s_parent.name, t_parent.name, fk.name, fkc.constraint_column_id;
