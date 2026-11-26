using System.Reflection;
using System.Runtime.CompilerServices;
using AppBrief.Extractors.Database.Connection;
using AppBrief.Extractors.Database.Queries;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Extractors;

[TestFixture]
public class ReadOnlyGatewayAndConnectionTests
{
    [Test]
    public void SqlConnectionOptions_DefaultsAndMaskedToString_FR_SEC_05()
    {
        var options = new SqlConnectionOptions(
            server: "localhost",
            database: "TestDb",
            authMode: SqlAuthMode.SqlPassword,
            userName: "sa",
            password: "TopSecretPassword123!",
            trustServerCertificate: false,
            connectTimeoutSeconds: 20,
            commandTimeoutSeconds: 45);

        Assert.That(options.Server, Is.EqualTo("localhost"));
        Assert.That(options.Database, Is.EqualTo("TestDb"));
        Assert.That(options.TrustServerCertificate, Is.False);
        Assert.That(options.ConnectTimeoutSeconds, Is.EqualTo(20));
        Assert.That(options.CommandTimeoutSeconds, Is.EqualTo(45));

        // Masked ToString
        var str = options.ToString();
        Assert.That(str, Does.Not.Contain("TopSecretPassword123!"));
        Assert.That(str, Does.Contain("***MASKED***"));
    }

    [Test]
    public void SqlConnectionOptions_BoundsTimeouts_Correctly()
    {
        var low = new SqlConnectionOptions("srv", "db", connectTimeoutSeconds: -5, commandTimeoutSeconds: 0);
        Assert.That(low.ConnectTimeoutSeconds, Is.EqualTo(SqlConnectionOptions.MinTimeoutSeconds));
        Assert.That(low.CommandTimeoutSeconds, Is.EqualTo(SqlConnectionOptions.MinTimeoutSeconds));

        var high = new SqlConnectionOptions("srv", "db", connectTimeoutSeconds: 9999, commandTimeoutSeconds: 5000);
        Assert.That(high.ConnectTimeoutSeconds, Is.EqualTo(SqlConnectionOptions.MaxTimeoutSeconds));
        Assert.That(high.CommandTimeoutSeconds, Is.EqualTo(SqlConnectionOptions.MaxTimeoutSeconds));
    }

    [Test]
    public void SqlErrorClassifier_MapsErrorNumbers_ToDiagnostics_FR_INP_12()
    {
        var (cat1, fix1) = SqlErrorClassifier.Classify(18456, "Login failed for user 'sa'.");
        Assert.That(cat1, Is.EqualTo(ConnectionFailureCategory.BadCredentials));
        Assert.That(fix1, Does.Contain("username and password"));

        var (cat2, fix2) = SqlErrorClassifier.Classify(53, "The network path was not found.");
        Assert.That(cat2, Is.EqualTo(ConnectionFailureCategory.ServerUnreachable));
        Assert.That(fix2, Does.Contain("firewall"));

        var (cat3, fix3) = SqlErrorClassifier.Classify(-2, "Timeout expired.");
        Assert.That(cat3, Is.EqualTo(ConnectionFailureCategory.Timeout));
        Assert.That(fix3, Does.Contain("timeout window"));

        var (cat4, fix4) = SqlErrorClassifier.Classify(0, "The certificate chain was issued by an authority that is not trusted.");
        Assert.That(cat4, Is.EqualTo(ConnectionFailureCategory.CertificateNotTrusted));
        Assert.That(fix4, Does.Contain("Trust Server Certificate"));

        var (cat5, fix5) = SqlErrorClassifier.Classify(229, "The SELECT permission was denied on the object 'sys.tables'.");
        Assert.That(cat5, Is.EqualTo(ConnectionFailureCategory.PermissionMissing));
        Assert.That(fix5, Does.Contain("VIEW DEFINITION"));
    }

    [Test]
    public void AllRegisteredQueries_PassReadOnlySecurityValidation_FR_INP_08_FR_SEC_03()
    {
        var queryIds = new[]
        {
            "GetSchemas",
            "GetTables",
            "GetColumns",
            "GetIndexesAndKeys",
            "GetForeignKeys",
            "GetCheckConstraints",
            "GetProgrammableObjects",
            "GetParameters",
            "GetRolesAndMembers",
            "GetObjectPermissions",
            "GetExtendedProperties",
            "GetPartitionStats",
            "GetDependencies"
        };

        foreach (var id in queryIds)
        {
            var sql = ReadOnlyQueryGateway.GetRegisteredQuery(id);
            Assert.That(sql, Is.Not.Null.And.Not.Empty);

            Assert.DoesNotThrow(() => ReadOnlyQueryGateway.ValidateReadOnlyQuery(id, sql));
            Assert.That(sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) ||
                        sql.TrimStart().StartsWith("WITH", StringComparison.OrdinalIgnoreCase), Is.True);
            Assert.That(sql, Does.Not.Contain("INSERT"));
            Assert.That(sql, Does.Not.Contain("UPDATE"));
            Assert.That(sql, Does.Not.Contain("DELETE"));
            Assert.That(sql, Does.Not.Contain("DROP"));
            Assert.That(sql, Does.Not.Contain("ALTER"));
            Assert.That(sql, Does.Not.Contain("TRUNCATE"));
            Assert.That(sql, Does.Not.Contain("INTO"));
            Assert.That(sql, Does.Not.Contain("INFORMATION_SCHEMA"));
        }
    }

    [Test]
    public void ProhibitedQueries_FailReadOnlyValidation_WithActionableException()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ReadOnlyQueryGateway.ValidateReadOnlyQuery("bad1", "INSERT INTO sys.tables VALUES (1)"));

        Assert.Throws<InvalidOperationException>(() =>
            ReadOnlyQueryGateway.ValidateReadOnlyQuery("bad2", "SELECT * INTO #temp FROM sys.tables"));

        Assert.Throws<InvalidOperationException>(() =>
            ReadOnlyQueryGateway.ValidateReadOnlyQuery("bad3", "SELECT * FROM INFORMATION_SCHEMA.TABLES"));

        Assert.Throws<InvalidOperationException>(() =>
            ReadOnlyQueryGateway.ValidateReadOnlyQuery("bad4", "DROP TABLE sys.tables"));
    }

    [TestCase("CREATE TABLE dbo.Bad (Id int)")]
    [TestCase("ALTER TABLE dbo.Good ADD Bad int")]
    [TestCase("DROP TABLE dbo.Good")]
    [TestCase("INSERT INTO dbo.Good VALUES (1)")]
    [TestCase("UPDATE dbo.Good SET Id = 2")]
    [TestCase("DELETE FROM dbo.Good")]
    [TestCase("MERGE dbo.Good AS t USING dbo.Other AS s ON 1=0 WHEN NOT MATCHED THEN INSERT (Id) VALUES (1);")]
    [TestCase("TRUNCATE TABLE dbo.Good")]
    [TestCase("EXEC dbo.usp_DeleteAll")]
    [TestCase("SELECT 1; DELETE FROM dbo.Good")]
    [TestCase("WITH c AS (SELECT 1 AS Id) SELECT Id FROM c; EXEC dbo.usp_DeleteAll")]
    public void ReadOnlyGateway_RejectsEveryMutationAndMutatingBatch(string sql)
    {
        Assert.Throws<InvalidOperationException>(() => ReadOnlyQueryGateway.ValidateReadOnlyQuery("synthetic", sql));
    }

    [TestCase("SELECT name FROM sys.tables")]
    [TestCase("SELECT name FROM sys.columns")]
    [TestCase("SELECT name FROM sys.databases")]
    public void ReadOnlyGateway_AllowsCatalogAndMetadataSelects(string sql)
    {
        Assert.DoesNotThrow(() => ReadOnlyQueryGateway.ValidateReadOnlyQuery("catalog", sql));
    }
}
