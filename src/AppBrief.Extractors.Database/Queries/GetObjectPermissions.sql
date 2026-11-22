SELECT 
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
ORDER BY grantee.name, dp.permission_name, s.name, o.name;
