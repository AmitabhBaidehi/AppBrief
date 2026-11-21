using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Rendering;
using AppBrief.Diagrams.Scene;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class SvgRendererRoleTests
{
    [Test]
    public void SvgRenderer_EmitsRequiredDataRolesAndAttributes()
    {
        var shape = new SceneShape(
            new EntityId("node_1"),
            10, 10, 120, 60,
            "#fff", "#000", 4.0,
            new[] { new SceneText("Node Title", 20, 25, 10.0, "#000", true, 80.0) });

        var conn = new SceneConnector(
            new EntityId("node_1"),
            new EntityId("node_2"),
            new[] { (70.0, 70.0), (70.0, 120.0) },
            "#000",
            false,
            new SceneText("RelLabel", 75.0, 95.0, 9.0, "#000", false, 40.0));

        var group = new SceneShape(
            new EntityId("group_0"),
            5, 5, 200, 150,
            "#eee", "#ccc", 6.0,
            new[] { new SceneText("Group Header", 15, 20, 11.0, "#000", true, 100.0) },
            IsGroup: true);

        var scene = new DiagramScene(
            "Test Scene", "Caption", "Alt",
            300, 300,
            new[] { shape },
            new[] { conn },
            Array.Empty<SceneShape>(),
            new[] { group });

        var renderer = new SvgRenderer();
        var svg = renderer.Render(scene);

        // Assert role attributes
        Assert.That(svg, Does.Contain("data-role=\"node\""));
        Assert.That(svg, Does.Contain("data-role=\"node-text\""));
        Assert.That(svg, Does.Contain("data-role=\"group\""));
        Assert.That(svg, Does.Contain("data-role=\"group-title\""));
        Assert.That(svg, Does.Contain("data-role=\"edge\""));
        Assert.That(svg, Does.Contain("data-role=\"edge-label\""));

        // Assert connectivity data
        Assert.That(svg, Does.Contain("data-id=\"node_1\""));
        Assert.That(svg, Does.Contain("data-from=\"node_1\""));
        Assert.That(svg, Does.Contain("data-to=\"node_2\""));

        // Assert text length attribute
        Assert.That(svg, Does.Contain("textLength="));
    }
}
