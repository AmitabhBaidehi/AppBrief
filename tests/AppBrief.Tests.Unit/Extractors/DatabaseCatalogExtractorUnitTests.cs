using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Extractors.Database.Catalog;
using AppBrief.Extractors.Database.Stage;
using AppBrief.FactStore.Migrations;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Extractors;

[TestFixture]
public class DatabaseCatalogExtractorUnitTests
{
    private string _tempDbPath = null!;

    [SetUp]
    public void SetUp()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), "AppBrief_FactStore_CatTest_" + Guid.NewGuid().ToString("N") + ".db");
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_tempDbPath))
        {
            try { File.Delete(_tempDbPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private async Task<SqliteFactStore> CreateStoreAsync()
    {
        var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();
        return store;
    }

    [Test]
    public async Task Extractor_WithFakeCatalogSource_ExtractsDeterministicallyAndMasksSecrets()
    {
        var fakeSnapshot = CreateFakeSnapshot();
        var fakeSource = new FakeCatalogDataSource(fakeSnapshot);

        await using var store = await CreateStoreAsync();
        using var stage = new DatabaseCatalogExtractorStage(fakeSource, store, "TestServer", "EnterpriseDb");

        var units = await stage.GetWorkUnitsAsync();
        Assert.That(units, Is.Not.Empty);
        Assert.That(units, Does.Contain("catalog.roles_and_permissions"));
        Assert.That(units, Does.Contain("schema.sales.tables"));
        Assert.That(units, Does.Contain("schema.sales.procedures"));

        var progress = new TestProgressReporter();
        foreach (var unit in units)
        {
            var res = await stage.ExecuteUnitAsync(unit, progress);
            Assert.That(res.Status, Is.EqualTo(WorkStatus.Done), $"Unit {unit} must complete with Done status");
        }

        // Verify stored facts
        var tables = new List<Fact>();
        await foreach (var fact in store.QueryByTypeAsync(EntityType.Table))
        {
            tables.Add(fact);
        }

        Assert.That(tables.Count, Is.EqualTo(2));
        var orderTbl = tables.FirstOrDefault(t => t.Name == "sales.tbl_Orders");
        Assert.That(orderTbl, Is.Not.Null);
        Assert.That(orderTbl!.DisplayDataJson, Does.Contain("\"Table\":\"tbl_Orders\""));

        // Verify secret was masked in default constraint
        Assert.That(orderTbl.DisplayDataJson, Does.Not.Contain("FAKE_SecretApiToken12345"));
        Assert.That(orderTbl.DisplayDataJson, Does.Contain("***MASKED***"));

        // Verify encrypted procedure
        var procs = new List<Fact>();
        await foreach (var p in store.QueryByTypeAsync(EntityType.Procedure))
        {
            procs.Add(p);
        }

        var encProc = procs.FirstOrDefault(p => p.Name == "sales.usp_EncryptedAction");
        Assert.That(encProc, Is.Not.Null);
        Assert.That(encProc!.DisplayDataJson, Does.Contain("definition not readable: WITH ENCRYPTION"));
        Assert.That(encProc.Confidence, Is.EqualTo(Confidence.NeedsReview));

        // Verify roles
        var roles = new List<Fact>();
        await foreach (var r in store.QueryByTypeAsync(EntityType.Role))
        {
            roles.Add(r);
        }
        Assert.That(roles.Count, Is.EqualTo(1));
        Assert.That(roles[0].Name, Is.EqualTo("app_reader"));
    }

    [Test]
    public async Task ReRunning_OnSameStore_DoesNotDuplicateFacts_NFR_REL_04()
    {
        var fakeSnapshot = CreateFakeSnapshot();
        var fakeSource = new FakeCatalogDataSource(fakeSnapshot);

        await using var store = await CreateStoreAsync();
        using var stage = new DatabaseCatalogExtractorStage(fakeSource, store, "TestServer", "EnterpriseDb");

        var units = await stage.GetWorkUnitsAsync();
        var progress = new TestProgressReporter();

        // Run 1
        foreach (var unit in units)
        {
            await stage.ExecuteUnitAsync(unit, progress);
        }

        var count1 = 0;
        await foreach (var _ in store.QueryByTypeAsync(EntityType.Table)) count1++;

        // Run 2 (Re-run)
        foreach (var unit in units)
        {
            await stage.ExecuteUnitAsync(unit, progress);
        }

        var count2 = 0;
        await foreach (var _ in store.QueryByTypeAsync(EntityType.Table)) count2++;

        Assert.That(count2, Is.EqualTo(count1), "Re-running must not duplicate entity records.");
    }

    private static DatabaseCatalogSnapshot CreateFakeSnapshot()
    {
        var schemas = new List<SchemaModel>
        {
            new(1, "sales")
        };

        var tables = new List<TableModel>
        {
            new(101, "sales", "tbl_Customers", true),
            new(102, "sales", "tbl_Orders", true)
        };

        var columns = new List<ColumnModel>
        {
            new(101, "sales", "tbl_Customers", 1, "CustomerId", "bigint", 8, 19, 0, false, true, false, null, false, null),
            new(101, "sales", "tbl_Customers", 2, "CustomerName", "nvarchar", 200, 0, 0, false, false, false, null, false, null),
            new(102, "sales", "tbl_Orders", 1, "OrderId", "bigint", 8, 19, 0, false, true, false, null, false, null),
            new(102, "sales", "tbl_Orders", 2, "CustomerId", "bigint", 8, 19, 0, false, false, false, null, false, null),
            new(102, "sales", "tbl_Orders", 3, "ApiKeySecret", "nvarchar", 200, 0, 0, false, false, false, null, false, "(apikey = 'FAKE_SecretApiToken12345')")
        };

        var indexes = new List<IndexKeyModel>
        {
            new(101, "sales", "tbl_Customers", 1, "PK_tbl_Customers", "CLUSTERED", true, true, false, 1, false, "CustomerId"),
            new(102, "sales", "tbl_Orders", 1, "PK_tbl_Orders", "CLUSTERED", true, true, false, 1, false, "OrderId"),
            new(102, "sales", "tbl_Orders", 2, "IX_tbl_Orders_CustomerId", "NONCLUSTERED", false, false, false, 1, false, "CustomerId")
        };

        var foreignKeys = new List<ForeignKeyModel>
        {
            new(201, "FK_tbl_Orders_CustomerId", "sales", "tbl_Orders", "sales", "tbl_Customers", 1, "CustomerId", "CustomerId", "NO_ACTION", "NO_ACTION")
        };

        var checkConstraints = new List<CheckConstraintModel>
        {
            new(301, "CK_tbl_Orders_OrderId", "sales", "tbl_Orders", "([OrderId]>(0))")
        };

        var procs = new List<ProgrammableObjectModel>
        {
            new(401, "sales", "usp_GetCustomerOrders", "SQL_STORED_PROCEDURE", "CREATE PROCEDURE sales.usp_GetCustomerOrders AS SELECT * FROM sales.tbl_Orders;", false, false),
            new(402, "sales", "usp_EncryptedAction", "SQL_STORED_PROCEDURE", null, true, true)
        };

        var parameters = new List<ParameterModel>
        {
            new(401, "sales", "usp_GetCustomerOrders", 1, "@CustomerId", "bigint", 8, 19, 0, false, false, null)
        };

        var roles = new List<RoleMemberModel>
        {
            new(501, "app_reader", "AliceUser")
        };

        var permissions = new List<ObjectPermissionModel>
        {
            new("OBJECT_OR_COLUMN", "SELECT", "GRANT", "app_reader", "sales", "tbl_Orders")
        };

        var extProps = new List<ExtendedPropertyModel>
        {
            new("OBJECT_OR_COLUMN", 102, 0, "sales", "tbl_Orders", null, "MS_Description", "Table storing customer sales orders")
        };

        return new DatabaseCatalogSnapshot(
            Schemas: schemas,
            Tables: tables,
            Columns: columns,
            Indexes: indexes,
            ForeignKeys: foreignKeys,
            CheckConstraints: checkConstraints,
            ProgrammableObjects: procs,
            Parameters: parameters,
            RolesAndMembers: roles,
            ObjectPermissions: permissions,
            ExtendedProperties: extProps);
    }

    private sealed class FakeCatalogDataSource : ICatalogDataSource
    {
        private readonly DatabaseCatalogSnapshot _snapshot;

        public FakeCatalogDataSource(DatabaseCatalogSnapshot snapshot)
        {
            _snapshot = snapshot;
        }

        public ValueTask<DatabaseCatalogSnapshot> LoadCatalogSnapshotAsync(bool includePartitionStats = false, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(_snapshot);
        }
    }

    private sealed class TestProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
    }
}
