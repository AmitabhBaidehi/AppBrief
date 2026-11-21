using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Checking;
using AppBrief.Diagrams.Rendering;
using AppBrief.Diagrams.Scene;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class DiagramCheckerTests
{
    private readonly DiagramChecker _checker = new(PageTarget.A4Landscape);

    [Test]
    public void Check1_OverlappingShapes_FailsWhenShapesOverlap()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 10, 10, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 50, 30, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, Array.Empty<SceneConnector>(), Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-01-OVERLAP"), Is.True);
    }

    [Test]
    public void Check2_OutOfBounds_FailsWhenShapeExtendsPastCanvas()
    {
        var shape = new SceneShape(new EntityId("S1"), 350, 10, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape }, Array.Empty<SceneConnector>(), Array.Empty<SceneShape>());

        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-02-BOUNDS"), Is.True);
    }

    [Test]
    public void Check3_FontSize_FailsWhenTextScalesBelow9Pt()
    {
        // TotalWidth huge (e.g. 3000px) scaling down heavily to A4Landscape width
        var text = new SceneText("Small", 20, 20, 9.0, "#000");
        var shape = new SceneShape(new EntityId("S1"), 10, 10, 100, 50, "#FFF", "#000", 8, new[] { text });
        var scene = new DiagramScene("Title", "Cap", "Alt", 3000, 1000, new[] { shape }, Array.Empty<SceneConnector>(), Array.Empty<SceneShape>());

        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-03-FONTSIZE"), Is.True);
    }

    [Test]
    public void Check4_Attachment_FailsWhenConnectorDoesNotTouchBoundary()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 10, 10, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 200, 10, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        // Origin at 150, 20 (not touching S1 at 110, 35)
        var points = new (double X, double Y)[] { (150, 20), (200, 20) };
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 500, 500, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-04-ATTACHMENT"), Is.True);
    }

    [Test]
    public void Check5_Orthogonality_FailsWhenSegmentIsDiagonal()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 10, 10, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 200, 100, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        // Diagonal segment from (110, 35) to (200, 125)
        var points = new (double X, double Y)[] { (110, 35), (200, 125) };
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 500, 500, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-05-ORTHOGONAL"), Is.True);
    }

    [Test]
    public void PassingScene_PassesAllChecks()
    {
        var text = new SceneText("Valid Title", 20, 25, 12.0, "#000", true);
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, new[] { text });
        var shape2 = new SceneShape(new EntityId("S2"), 250, 50, 100, 50, "#FFF", "#000", 8, new[] { text });

        // Pure orthogonal connector attached at boundary (150, 75) -> (250, 75)
        var points = new (double X, double Y)[] { (150, 75), (250, 75) };
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 500, 300, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.True);
        Assert.That(report.Findings, Is.Empty);
    }
}
