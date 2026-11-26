using AppBrief.App.Services;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class DiagramArtifactServiceTests
{
    [Test]
    public async Task RenderAsync_ReturnsAccessibleSvgAndPrintResolutionPng()
    {
        var source = new EntityId("table-orders");
        var target = new EntityId("table-customers");
        var graph = new DiagramGraph(
            "Orders ERD",
            "Two related tables.",
            "Orders references Customers through a foreign key.",
            [
                new DiagramNode(source, "dbo.Orders", DiagramLayer.Data, BodyLines: ["OrderId : int", "CustomerId : int"]),
                new DiagramNode(target, "dbo.Customers", DiagramLayer.Data, BodyLines: ["CustomerId : int"])
            ],
            [new DiagramEdge(source, target, "FK")],
            []);

        var artifact = await new DiagramArtifactService().RenderAsync(graph);

        Assert.That(artifact.Svg, Does.Contain("<svg"));
        Assert.That(artifact.Svg, Does.Contain("Orders references Customers"));
        Assert.That(artifact.Png.Length, Is.GreaterThan(100));
        Assert.That(artifact.Png.Span[..8].ToArray(), Is.EqualTo(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        Assert.That(artifact.AltText, Is.EqualTo(graph.AltText));
    }
}
