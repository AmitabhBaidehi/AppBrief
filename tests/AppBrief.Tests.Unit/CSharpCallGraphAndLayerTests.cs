using AppBrief.Contracts.Facts;
using AppBrief.Core.Workspace;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Parsing;
using AppBrief.Extractors.Code.Stage;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Progress;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class CSharpCallGraphAndLayerTests
{
    private static DiscoveredType MakeType(string fqn, string name, params string[] baseTypes) => new(
        fqn, name, "Demo", "class", "public", "a.cs", 1, false, false, null,
        baseTypes, Array.Empty<string>(), Array.Empty<DiscoveredAttributeInfo>(), Array.Empty<DiscoveredMember>());

    [Test]
    public void LayerClassifier_ClassifiesAllFiveLayers()
    {
        var pres = MakeType("MyApp.Web.OrdersController", "OrdersController", "Controller");
        var bus = MakeType("MyApp.Domain.OrderService", "OrderService");
        var data = MakeType("MyApp.Data.OrderRepository", "OrderRepository");
        var integ = MakeType("MyApp.Gateways.PaymentGateway", "PaymentGateway");
        var infra = MakeType("MyApp.Common.AppLogger", "AppLogger");

        Assert.That(LayerClassifier.Classify(pres), Is.EqualTo(LayerClassifier.Presentation));
        Assert.That(LayerClassifier.Classify(bus), Is.EqualTo(LayerClassifier.Business));
        Assert.That(LayerClassifier.Classify(data), Is.EqualTo(LayerClassifier.DataAccess));
        Assert.That(LayerClassifier.Classify(integ), Is.EqualTo(LayerClassifier.Integration));
        Assert.That(LayerClassifier.Classify(infra), Is.EqualTo(LayerClassifier.Infrastructure));
    }

    [Test]
    public async Task Stage_EmitsLayerAndCallsRelationships_IncludingCandidateInterfaceImplementations()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "appbrief-callgraph-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var srcDir = Path.Combine(tempDir, "src", "DemoProj");
            Directory.CreateDirectory(srcDir);
            await File.WriteAllTextAsync(Path.Combine(srcDir, "DemoProj.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");
            await File.WriteAllTextAsync(Path.Combine(srcDir, "Services.cs"), """
                namespace DemoProj;
                public interface INotifier { void Send(); }
                public class EmailNotifier : INotifier { public void Send() { } }
                public class SmsNotifier : INotifier { public void Send() { } }
                public class OrderController
                {
                    private readonly INotifier _notifier = new EmailNotifier();
                    public void PlaceOrder() { _notifier.Send(); SaveOrder(); }
                    private void SaveOrder() { }
                }
                """);

            var wsDir = Path.Combine(tempDir, "ws");
            var ws = new WorkspaceService();
            var layout = ws.CreateWorkspace(wsDir, "CallGraphTest");

            using var store = new SqliteFactStore(layout.FactStorePath);
            await store.InitializeAsync();
            await using var ledger = new SqliteCoverageLedger(layout.FactStorePath);
            await ledger.InitializeAsync();

            var reporter = new PipelineProgressReporter();
            var inv = new CodeInventoryStage(store, ledger, Path.Combine(tempDir, "src"));
            await inv.ExecuteAsync(reporter);

            var csharp = new CSharpExtractorStage(store, ledger, Path.Combine(tempDir, "src"));
            var units = await csharp.GetWorkUnitsAsync();
            foreach (var u in units) await csharp.ExecuteUnitAsync(u, reporter);

            var types = new List<Fact>();
            await foreach (var t in store.QueryByTypeAsync(EntityType.Type)) types.Add(t);
            var ctrl = types.Single(t => t.Name == "OrderController");
            Assert.That(ctrl.DisplayDataJson, Does.Contain("\"Layer\":\"Presentation\""));

            var members = new List<Fact>();
            await foreach (var m in store.QueryByTypeAsync(EntityType.Member)) members.Add(m);
            var placeOrder = members.Single(m => m.Name == "PlaceOrder");

            var calls = new List<Relationship>();
            await foreach (var r in store.QueryOutgoingRelationshipsAsync(placeOrder.Id, "Calls")) calls.Add(r);
            Assert.That(calls.Count, Is.EqualTo(3)); // Send (2 candidates) + SaveOrder (1 confirmed)
            Assert.That(calls.Count(c => c.Confidence == Confidence.Confirmed), Is.EqualTo(1));
            Assert.That(calls.Count(c => c.Confidence == Confidence.Inferred), Is.EqualTo(2));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch (IOException) { }
        }
    }
}
