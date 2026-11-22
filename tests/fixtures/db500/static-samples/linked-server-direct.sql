-- ===========================================================================
-- Static T-SQL Sample: Direct 4-Part Linked-Server Statements (FR-DB-04 / M3b)
-- NOTE: FOR OFFLINE T-SQL PARSER TESTING ONLY. DO NOT EXECUTE AGAINST SQL SERVER.
-- ===========================================================================

-- 1. Direct 4-part SELECT statement
SELECT PartId, PartNumber, UnitPrice
FROM [LINKED_SRV_ORACLE].[RemoteCatalog].[catalog].[PartMaster]
WHERE IsActive = 1;

-- 2. Direct 4-part INSERT INTO ... SELECT statement
INSERT INTO inventory.tbl_PartLocalCache (PartId, PartNumber, UnitPrice)
SELECT PartId, PartNumber, UnitPrice
FROM [LINKED_SRV_ORACLE].[RemoteCatalog].[catalog].[PartMaster]
WHERE LastUpdatedUtc >= DATEADD(day, -7, GETUTCDATE());
