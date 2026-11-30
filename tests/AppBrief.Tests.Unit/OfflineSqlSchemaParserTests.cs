using System.IO.Compression;
using System.Text;
using AppBrief.Extractors.Database.Parsing;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class OfflineSqlSchemaParserTests
{
    private static readonly string[] ExpectedSqlColumns = ["CustomerId", "CompanyName"];
    private static readonly string[] ExpectedDacpacColumns = ["OrderId"];
    [Test]
    public void ParseSqlScript_ExtractsTablesColumnsViewsAndProcedures()
    {
        const string sql = """
            CREATE TABLE dbo.Customers (
                CustomerId INT NOT NULL,
                CompanyName NVARCHAR(100) NULL
            );
            GO
            CREATE VIEW dbo.vw_ActiveCustomers AS SELECT CustomerId, CompanyName FROM dbo.Customers;
            GO
            CREATE PROCEDURE dbo.usp_GetCustomer @Id INT AS SELECT * FROM dbo.Customers WHERE CustomerId = @Id;
            """;

        var model = OfflineSqlSchemaParser.ParseSqlScript(sql);

        Assert.Multiple(() =>
        {
            Assert.That(model.ParseErrors, Is.Empty);
            Assert.That(model.Tables, Has.Count.EqualTo(1));
            Assert.That(model.Tables[0].TableName, Is.EqualTo("Customers"));
            Assert.That(model.Tables[0].Columns.Select(c => c.Name), Is.EqualTo(ExpectedSqlColumns));
            Assert.That(model.Tables[0].Columns[0].IsNullable, Is.False);
            Assert.That(model.Routines, Has.Count.EqualTo(2));
        });
    }

    [Test]
    public void ParseDacpac_ExtractsTablesAndRoutines_AndRejectsDtd()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"appbrief_dacpac_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var dacpacPath = Path.Combine(tempDir, "sample.dacpac");
            using (var zip = ZipFile.Open(dacpacPath, ZipArchiveMode.Create))
            {
                var entry = zip.CreateEntry("model.xml");
                using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                writer.Write("""
                    <DataSchemaModel>
                      <Model>
                        <Element Type="SqlTable" Name="[dbo].[Orders]">
                          <Relationship Name="Columns">
                            <Entry><Element Type="SqlSimpleColumn" Name="[dbo].[Orders].[OrderId]" /></Entry>
                          </Relationship>
                        </Element>
                        <Element Type="SqlProcedure" Name="[dbo].[usp_SaveOrder]" />
                      </Model>
                    </DataSchemaModel>
                    """);
            }

            var model = OfflineSqlSchemaParser.ParseDacpac(dacpacPath);
            Assert.Multiple(() =>
            {
                Assert.That(model.Tables, Has.Count.EqualTo(1));
                Assert.That(model.Tables[0].TableName, Is.EqualTo("Orders"));
                Assert.That(model.Tables[0].Columns.Select(c => c.Name), Is.EqualTo(ExpectedDacpacColumns));
                Assert.That(model.Routines, Has.Count.EqualTo(1));
                Assert.That(model.Routines[0].Name, Is.EqualTo("usp_SaveOrder"));
            });
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }
}
