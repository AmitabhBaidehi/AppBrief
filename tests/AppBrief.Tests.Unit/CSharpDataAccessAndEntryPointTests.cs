using AppBrief.Extractors.Code.Parsing;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class CSharpDataAccessAndEntryPointTests
{
    [Test]
    public void ExtractFile_CapturesAdoDapperEfAndEntryPoints()
    {
        const string code = """
            using System.Threading.Tasks;
            namespace Sample;

            public class AppDbContext : DbContext
            {
                public DbSet<Order> Orders { get; set; }
            }

            public class OrdersController
            {
                [HttpGet("api/orders")]
                public void GetAll()
                {
                    var cmd = new SqlCommand("usp_GetOrders");
                    var rows = conn.QueryAsync("SELECT Id FROM Orders");
                }
            }

            public class Global
            {
                protected void Application_Start() { }
            }

            public class OrderPage
            {
                protected void Page_Load(object sender, System.EventArgs e) { }
            }

            public class SyncWorker : BackgroundService
            {
                protected Task ExecuteAsync() => Task.CompletedTask;
            }
            """;

        var result = CSharpSyntaxExtractor.ExtractFile("Sample.cs", "Sample.cs", "SampleProj", code);

        Assert.That(result.DataAccessUsages, Is.Not.Null);
        Assert.That(result.DataAccessUsages!.Any(d => d.Technology == "EntityFramework" && d.TargetName == "Order"), Is.True);
        Assert.That(result.DataAccessUsages!.Any(d => d.Technology == "ADO.NET" && d.TargetName == "usp_GetOrders"), Is.True);
        Assert.That(result.DataAccessUsages!.Any(d => d.Technology == "Dapper" && d.TargetName.Contains("SELECT Id FROM Orders", StringComparison.Ordinal)), Is.True);

        Assert.That(result.EntryPoints, Is.Not.Null);
        Assert.That(result.EntryPoints!.Any(e => e.Kind == "MvcOrApiAction" && e.Name == "GetAll"), Is.True);
        Assert.That(result.EntryPoints!.Any(e => e.Kind == "GlobalAsaxHandler" && e.Name == "Application_Start"), Is.True);
        Assert.That(result.EntryPoints!.Any(e => e.Kind == "WebFormsPageEvent" && e.Name == "Page_Load"), Is.True);
        Assert.That(result.EntryPoints!.Any(e => e.Kind == "BackgroundJob" && e.Name == "ExecuteAsync"), Is.True);
    }

    [Test]
    public void JsTsExtractor_CapturesFetchAxiosAjaxAndExports()
    {
        const string js = """
            export async function loadOrders() {
                return await fetch('/api/orders');
            }
            $.ajax({ url: '/api/legacy', method: 'GET' });
            axios.post('/api/submit', {});
            """;
        var items = JsTsExtractor.Extract("scripts/app.js", js);
        Assert.That(items.Any(i => i.Kind == "fetch" && i.Target == "/api/orders"), Is.True);
        Assert.That(items.Any(i => i.Kind == "jquery-ajax" && i.Target == "/api/legacy"), Is.True);
        Assert.That(items.Any(i => i.Kind == "axios" && i.Target == "/api/submit"), Is.True);
        Assert.That(items.Any(i => i.Kind == "export-function" && i.Target == "loadOrders"), Is.True);
    }
}
