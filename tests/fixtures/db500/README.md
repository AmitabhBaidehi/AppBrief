# AppBrief 500-Table Sample Database Fixture (db500)

This fixture provides a realistic 500-table enterprise database schema designed for milestone verification:
- **AT-02**: Verification of full database dictionary and ERD subject area generation.
- **AT-07**: Verification of secret masking across schema objects, procedure bodies, defaults, and extended properties.
- **AT-19**: Verification that extraction operates with read-only permissions and does not modify the target database.
- **AT-20**: Verification of diagnostic limitation reporting for unsupported dynamic SQL and reflection patterns.

## Object Inventory

| Object Category | Count | Specification Rule | Notes |
| :--- | :--- | :--- | :--- |
| **Schemas / Subject Areas** | 12 | FR-DB-06 | sales, inventory, hr, finance, logistics, crm, procurement, catalog, billing, support, analytics, compliance |
| **Tables** | 500 | AT-02, FR-DB-01 | Minimum 15 tables per subject area, diverse data types |
| **Views** | 60 | FR-DB-02 | Single and joined views across domain entities |
| **Stored Procedures** | 120 | FR-DB-02, FR-DB-03 | Known SELECT/INSERT/UPDATE/DELETE/EXEC operations |
| **Functions** | 30 | FR-DB-02 | Scalar, Inline TVF, and Multi-statement TVF |
| **Triggers** | 40 | FR-DB-02 | DML triggers across multiple schemas |
| **Database Roles** | 4 | FR-DB-02 | app_reader, app_writer, app_analyst, app_admin with explicit GRANT/DENY permissions |
| **Foreign Keys** | 355 | FR-DB-01 | Single, composite, self-referencing, and cross-subject-area |
| **Secondary Indexes** | 341 | FR-DB-01 | Supporting non-clustered indexes |

## Planted Design Observations & Limitation Cases

1. **Tables Without Primary Key (Heaps):** 6 tables (e.g. `sales.Entries`).
2. **Foreign Keys Without Supporting Index:** 14 FKs.
3. **Unreferenced Objects:** 15 tables never referenced by any view or procedure.
4. **AT-20 Dynamic SQL Procedures:** 8 procedures with concatenated dynamic SQL strings.
5. **FR-DB-04 External References:** 3 cross-database procedures (`RemoteErpDb.shared...`) and 1 linked-server procedure (`[LINKED_SRV_ORACLE]...`).
6. **FR-DB-12 Encrypted Procedure:** 1 procedure created `WITH ENCRYPTION`.
7. **AT-07 Planted Fake Secrets:** 6 secrets prefixed with `FAKE_` planted in procedure connection strings, column defaults, extended properties, view literals, trigger bodies, and function constants.

## Limits & Static Samples Note

- **Linked-Server Execution Limit:** In the live SQL Server fixture (`schema.sql`), the 4-part linked-server reference in `catalog.usp_Products_Action_60` is executed dynamically via `sp_executesql`. SQL Server's query compiler resolves static 4-part table references at procedure creation time, which requires an active network connection to the remote linked server and fails in isolated test environments.
- **Static Parser Sample:** The direct, unescaped 4-part linked-server statement is preserved in `static-samples/linked-server-direct.sql` for offline T-SQL parser verification in Milestone M3b. It is never executed in SQL Server and is not part of `schema.sql` or `apply-db500.ps1`.
- **Supported SQL Server Range:** SQL Server 2016 through 2025; 2012/2014 best effort. All catalog queries use SQL Server 2012-compatible catalog views without `STRING_AGG` or `STRING_SPLIT`.

## Application Instructions

To apply this fixture to a local SQL Server or LocalDB instance:
```powershell
./apply-db500.ps1 -ServerInstance "(localdb)\MSSQLLocalDB" -DatabaseName "AppBrief_Db500"
```
