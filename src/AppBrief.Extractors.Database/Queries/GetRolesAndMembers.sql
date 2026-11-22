SELECT 
    r.principal_id AS RoleId,
    r.name AS RoleName,
    m.name AS MemberName
FROM sys.database_principals r
LEFT JOIN sys.database_role_members rm ON r.principal_id = rm.role_principal_id
LEFT JOIN sys.database_principals m ON rm.member_principal_id = m.principal_id
WHERE r.type = 'R' AND r.is_fixed_role = 0 AND r.name NOT IN ('public')
ORDER BY r.name, m.name;
