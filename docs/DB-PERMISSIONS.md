# SQL Server Minimum Permissions Model (AppBrief)

AppBrief requires minimal, read-only metadata access to analyze database structures without accessing or modifying user data (FR-INP-08, FR-SEC-03, FR-DB-12, AT-19).

## 1. Principle of Least Privilege

AppBrief NEVER executes `INSERT`, `UPDATE`, `DELETE`, `DROP`, `ALTER`, `CREATE`, `TRUNCATE`, or `SELECT INTO` against user tables, and never queries table rows directly (FR-DB-08).

### Mandatory Permissions

To extract complete database metadata, the database user/login must have:

1. **`CONNECT`** to the target database:
   ```sql
   GRANT CONNECT TO [AppBriefUser];
   ```
2. **`VIEW DEFINITION`** on the database:
   ```sql
   GRANT VIEW DEFINITION TO [AppBriefUser];
   ```
   *Impact if missing*: Stored procedure, view, function, and trigger definition text in `sys.sql_modules` will return `NULL`.
### Optional Permissions (Row Counts & Storage Allocation)

Row-count and table space metadata extraction is strictly optional (FR-DB-08) and guarded by a visible configuration switch (`includePartitionStats`). When enabled, the permission required depends on the SQL Server version family:

- **SQL Server 2022+ (v16.0+)**:
  ```sql
  GRANT VIEW DATABASE PERFORMANCE STATE TO [AppBriefUser];
  ```
- **SQL Server 2016–2019 (v13.0–v15.0)**:
  ```sql
  GRANT VIEW DATABASE STATE TO [AppBriefUser];
  ```

*Impact if missing*: If this optional permission is not granted, row count and partition storage space facts are omitted (`null`), but all schema, table, column, index, constraint, and code definitions continue to extract completely without error.

## 2. Explicitly Forbidden Permissions

The AppBrief database user **MUST NOT** be granted:
- `db_owner`
- `db_datawriter`
- `db_ddladmin`
- `db_datareader` (not required; metadata is extracted entirely from system catalog views `sys.*`).

## 3. Detecting Hidden Metadata (FR-DB-12)

If permissions are incomplete, SQL Server's catalog views silently filter rows or return `NULL` for definitions. AppBrief's metadata gateway verifies metadata accessibility:
- When `sys.sql_modules.definition` is `NULL` for an unencrypted object, AppBrief logs an actionable diagnostic:
  `"Missing VIEW DEFINITION permission on database [<db>]. Stored procedures, views, functions, and triggers definition text cannot be analyzed."`
- The object fact is preserved with status `DefinitionNotReadable` and reason `MissingViewDefinitionPermission`.
