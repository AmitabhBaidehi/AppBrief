using AppBrief.Extractors.Database.Parsing;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Extractors.Parsing;

[TestFixture]
public class TSqlModuleParserTests
{
    private TSqlModuleParser _parser = null!;

    [SetUp]
    public void SetUp()
    {
        _parser = new TSqlModuleParser(160);
    }

    [Test]
    public void ParseModule_SelectStatement_ExtractsReferencedTableAndSelectOp()
    {
        const string sql = @"
CREATE PROCEDURE sales.usp_GetOrderSummary
AS
BEGIN
    SELECT OrderId, TotalAmount FROM sales.Orders WHERE IsActive = 1;
END;";

        var res = _parser.ParseModule(sql, "sales");
        Assert.That(res.Success, Is.True);
        Assert.That(res.References.Count, Is.EqualTo(1));
        var r = res.References[0];
        Assert.That(r.SchemaName, Is.EqualTo("sales"));
        Assert.That(r.ObjectName, Is.EqualTo("Orders"));
        Assert.That(r.Operation, Is.EqualTo(DatabaseOperation.Select));
        Assert.That(r.IsCrossDatabase, Is.False);
        Assert.That(r.IsLinkedServer, Is.False);
    }

    [Test]
    public void ParseModule_InsertUpdateDelete_ExtractsMutations()
    {
        const string sql = @"
CREATE PROCEDURE inventory.usp_ProcessBatch
AS
BEGIN
    INSERT INTO inventory.Batches (Name) VALUES ('Batch1');
    UPDATE inventory.Stock SET Quantity = 0 WHERE Expired = 1;
    DELETE FROM inventory.OldLogs WHERE LogDate < '2020-01-01';
END;";

        var res = _parser.ParseModule(sql, "inventory");
        Assert.That(res.Success, Is.True);

        var insertOp = res.References.FirstOrDefault(r => r.ObjectName == "Batches");
        Assert.That(insertOp, Is.Not.Null);
        Assert.That(insertOp!.Operation, Is.EqualTo(DatabaseOperation.Insert));

        var updateOp = res.References.FirstOrDefault(r => r.ObjectName == "Stock");
        Assert.That(updateOp, Is.Not.Null);
        Assert.That(updateOp!.Operation, Is.EqualTo(DatabaseOperation.Update));

        var deleteOp = res.References.FirstOrDefault(r => r.ObjectName == "OldLogs");
        Assert.That(deleteOp, Is.Not.Null);
        Assert.That(deleteOp!.Operation, Is.EqualTo(DatabaseOperation.Delete));
    }

    [Test]
    public void ParseModule_CteAndTempTable_ExcludedFromRealReferences()
    {
        const string sql = @"
CREATE PROCEDURE hr.usp_EmployeeHierarchy
AS
BEGIN
    WITH DirectReports AS (
        SELECT EmployeeId, ManagerId FROM hr.Employees
    )
    SELECT * INTO #TempHierarchy FROM DirectReports;

    SELECT * FROM #TempHierarchy;
END;";

        var res = _parser.ParseModule(sql, "hr");
        Assert.That(res.Success, Is.True);

        // DirectReports CTE and #TempHierarchy must NOT be in references
        Assert.That(res.References.Any(r => r.ObjectName == "DirectReports"), Is.False);
        Assert.That(res.References.Any(r => r.ObjectName == "#TempHierarchy"), Is.False);

        // Real table Employees must be present
        Assert.That(res.References.Any(r => r.ObjectName == "Employees"), Is.True);

        // Temp tables list contains #TempHierarchy
        Assert.That(res.TempTablesUsed, Does.Contain("#TempHierarchy"));
    }

    [Test]
    public void ParseModule_CrossDatabase3PartName_FlaggedCrossDatabase()
    {
        const string sql = @"
CREATE PROCEDURE finance.usp_GetRemoteSchedule
AS
BEGIN
    SELECT * FROM RemoteErpDb.shared.Schedules;
END;";

        var res = _parser.ParseModule(sql, "finance");
        Assert.That(res.Success, Is.True);
        Assert.That(res.References.Count, Is.EqualTo(1));
        var r = res.References[0];
        Assert.That(r.DatabaseName, Is.EqualTo("RemoteErpDb"));
        Assert.That(r.SchemaName, Is.EqualTo("shared"));
        Assert.That(r.ObjectName, Is.EqualTo("Schedules"));
        Assert.That(r.IsCrossDatabase, Is.True);
        Assert.That(r.IsLinkedServer, Is.False);
    }

    [Test]
    public void ParseModule_LinkedServer4PartName_FlaggedLinkedServer()
    {
        const string sql = @"
CREATE PROCEDURE catalog.usp_GetVendorParts
AS
BEGIN
    SELECT PartId FROM [LINKED_SRV_ORACLE].[RemoteCatalog].[catalog].[PartMaster];
END;";

        var res = _parser.ParseModule(sql, "catalog");
        Assert.That(res.Success, Is.True);
        Assert.That(res.References.Count, Is.EqualTo(1));
        var r = res.References[0];
        Assert.That(r.ServerName, Is.EqualTo("LINKED_SRV_ORACLE"));
        Assert.That(r.DatabaseName, Is.EqualTo("RemoteCatalog"));
        Assert.That(r.SchemaName, Is.EqualTo("catalog"));
        Assert.That(r.ObjectName, Is.EqualTo("PartMaster"));
        Assert.That(r.IsLinkedServer, Is.True);
    }

    [Test]
    public void ParseModule_OpenRowsetAndOpenQuery_FlaggedAsExternal()
    {
        const string sql = @"
CREATE PROCEDURE support.usp_ExternalQuery
AS
BEGIN
    SELECT * FROM OPENQUERY(ORACLE_LINK, 'SELECT 1 FROM DUAL');
END;";

        var res = _parser.ParseModule(sql, "support");
        Assert.That(res.Success, Is.True);
        Assert.That(res.References.Any(r => r.IsLinkedServer && r.ObjectName == "OPENQUERY"), Is.True);
    }

    [Test]
    public void ParseModule_NestedExec_RecordedAsExecuteReference()
    {
        const string sql = @"
CREATE PROCEDURE finance.usp_RunLedger
AS
BEGIN
    EXEC finance.usp_CalculateLedgerTotals @FiscalYear = 2026;
END;";

        var res = _parser.ParseModule(sql, "finance");
        Assert.That(res.Success, Is.True);
        var execRef = res.References.FirstOrDefault(r => r.ObjectName == "usp_CalculateLedgerTotals");
        Assert.That(execRef, Is.Not.Null);
        Assert.That(execRef!.Operation, Is.EqualTo(DatabaseOperation.Execute));
    }

    [Test]
    public void ParseModule_DynamicSqlVariable_FlaggedUnresolvedDynamicSql()
    {
        const string sql = @"
CREATE PROCEDURE analytics.usp_DynamicQuery
    @tbl NVARCHAR(50)
AS
BEGIN
    DECLARE @sql NVARCHAR(MAX) = 'SELECT * FROM ' + QUOTENAME(@tbl);
    EXEC (@sql);
END;";

        var res = _parser.ParseModule(sql, "analytics");
        Assert.That(res.Success, Is.True);
        Assert.That(res.DynamicSqlOccurrences.Count, Is.GreaterThan(0));
        var d = res.DynamicSqlOccurrences[0];
        Assert.That(d.IsLiteral, Is.False);
        Assert.That(d.ConstructType, Does.Contain("EXEC"));
    }

    [Test]
    public void ParseModule_SpExecuteSqlLiteral_ParsesNestedFragmentWithLiteralMethod()
    {
        const string sql = @"
CREATE PROCEDURE sales.usp_DynamicLiteral
AS
BEGIN
    EXEC sp_executesql N'SELECT * FROM [LINKED_SRV_ORACLE].[RemoteCatalog].[catalog].[PartMaster]';
END;";

        var res = _parser.ParseModule(sql, "sales");
        Assert.That(res.Success, Is.True);
        Assert.That(res.DynamicSqlOccurrences.Count, Is.EqualTo(1));
        Assert.That(res.DynamicSqlOccurrences[0].IsLiteral, Is.True);

        // References should include the nested literal target with method ParsedFromLiteral
        var linkedRef = res.References.FirstOrDefault(r => r.ObjectName == "PartMaster");
        Assert.That(linkedRef, Is.Not.Null);
        Assert.That(linkedRef!.IsLinkedServer, Is.True);
        Assert.That(linkedRef.ExtractionMethod, Is.EqualTo("ParsedFromLiteral"));
    }

    [Test]
    public void ParseModule_SyntaxError_ReturnsCoverageReasonNeverThrows()
    {
        const string badSql = "CREATE PROCEDURE bad.Syntax AS SELECT * FROM ;";

        var res = _parser.ParseModule(badSql, "bad");
        Assert.That(res.Success, Is.False);
        Assert.That(res.ParseErrors.Count, Is.GreaterThan(0));
        Assert.That(res.ParseErrors[0], Does.Contain("Line"));
    }

    [Test]
    public void ParseModule_StaticSampleLinkedServerDirect_ProducesExactReferences()
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var dir = new DirectoryInfo(testDir);
        string? repoRoot = null;
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            {
                repoRoot = dir.FullName;
                break;
            }
            dir = dir.Parent;
        }

        Assert.That(repoRoot, Is.Not.Null);
        var samplePath = Path.Combine(repoRoot!, "tests", "fixtures", "db500", "static-samples", "linked-server-direct.sql");
        var sampleSql = File.ReadAllText(samplePath);

        var res = _parser.ParseModule(sampleSql, "dbo");
        Assert.That(res.Success, Is.True);

        // PartMaster linked-server reference
        var linkedRefs = res.References.Where(r => r.ObjectName == "PartMaster").ToList();
        Assert.That(linkedRefs.Count, Is.GreaterThan(0));
        Assert.That(linkedRefs.All(r => r.IsLinkedServer && r.ServerName == "LINKED_SRV_ORACLE"), Is.True);

        // tbl_PartLocalCache insert reference
        var localInsert = res.References.FirstOrDefault(r => r.ObjectName == "tbl_PartLocalCache");
        Assert.That(localInsert, Is.Not.Null);
        Assert.That(localInsert!.Operation, Is.EqualTo(DatabaseOperation.Insert));
    }
}
