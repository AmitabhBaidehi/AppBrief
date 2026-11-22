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
        var text = new SceneText("Valid Title", 20, 25, 12.0, "#000", true, 60.0);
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

    [Test]
    public void Check7_LabelOverflow_FailsWhenTextMeasuredWidthExceedsShapeRightBound()
    {
        // Shape width 50, text start at 10, measured width 60 -> Right 70 > 60
        var text = new SceneText("Very Long Label Exceeding Bounding Box", 10, 20, 10.0, "#000", false, 60.0);
        var shape = new SceneShape(new EntityId("S1"), 0, 0, 50, 40, "#FFF", "#000", 8, new[] { text });

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape }, Array.Empty<SceneConnector>(), Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-07-LABEL-OVERFLOW"), Is.True);
    }

    [Test]
    public void Check8_EdgeThroughNode_FailsWhenConnectorCrossesInteriorOfUnrelatedShape()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 10, 50, 50, 40, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var obstacle = new SceneShape(new EntityId("Obstacle"), 100, 50, 50, 40, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 200, 50, 50, 40, "#FFF", "#000", 8, Array.Empty<SceneText>());

        // Connector directly cutting through the interior of Obstacle (from 60,70 to 200,70)
        var points = new (double X, double Y)[] { (60, 70), (200, 70) };
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, obstacle, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-08-EDGE-THROUGH-NODE"), Is.True);
    }

    [Test]
    public void Check11_CollinearBorder_FailsWhenConnectorRunsAlongShapeBorder()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 50, 200, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        // Connector segment runs along right border (X=150) from Y=50 to Y=100
        var points = new (double X, double Y)[] { (150, 50), (150, 100), (150, 200) };
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-11-COLLINEAR-BORDER"), Is.True);
    }

    [Test]
    public void Check12a_LabelTouchOwn_FailsWhenConnectorCrossesItsOwnLabel()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 50, 250, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        var label = new SceneText("rel", 100, 150, 10.0, "#000", false, 40.0, IsPadded: false);
        var points = new (double X, double Y)[] { (100, 100), (100, 250) };
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false, label);

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-12a-LABEL-TOUCH-OWN"), Is.True);
    }

    [Test]
    public void Check12a_LabelTouchOwn_Padded_DoesNotFailChecker()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 50, 250, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        var label = new SceneText("rel", 100, 150, 10.0, "#000", false, 40.0, IsPadded: true);
        var points = new (double X, double Y)[] { (100, 100), (100, 250) };
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false, label);

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.True);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-12a-LABEL-TOUCH-OWN-PADDED"), Is.True);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-12a-LABEL-TOUCH-OWN"), Is.False);
    }

    [Test]
    public void Check12a_LabelBesideConnector_PassesCleanly()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 50, 250, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        // Beside connector (x=130 > connector at x=100)
        var label = new SceneText("rel", 130, 150, 10.0, "#000", false, 40.0, IsPadded: false);
        var points = new (double X, double Y)[] { (100, 100), (100, 250) };
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false, label);

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.IsSuccess, Is.True);
        Assert.That(report.Findings.Any(f => f.CheckId.StartsWith("CHK-12a", StringComparison.Ordinal)), Is.False);
    }

    [Test]
    public void Check12b_LabelTouchOther_FailsWhenConnectorCrossesAnotherEdgeLabel()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 50, 250, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape3 = new SceneShape(new EntityId("S3"), 200, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape4 = new SceneShape(new EntityId("S4"), 200, 250, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        // other edge label is placed at (100, 150)
        var label = new SceneText("other_rel", 100, 150, 10.0, "#000", false, 40.0);
        var otherConn = new SceneConnector(new EntityId("S3"), new EntityId("S4"), new (double X, double Y)[] { (200, 100), (200, 250) }, "#000", false, label);
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), new (double X, double Y)[] { (100, 100), (100, 250) }, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2, shape3, shape4 }, new[] { conn, otherConn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-12b-LABEL-TOUCH-OTHER"), Is.True);
    }

    [Test]
    public void Check12c_NodeTextTouch_FailsWhenConnectorCrossesNodeTextBoundingBox()
    {
        var text = new SceneText("Important Label", 60, 75, 10.0, "#000", false, 60.0);
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, new[] { text });
        var shape2 = new SceneShape(new EntityId("S2"), 50, 200, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        // Connector passes directly through (65, 75)
        var points = new (double X, double Y)[] { (65, 20), (65, 150), (100, 200) };
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-12c-NODE-TEXT-TOUCH"), Is.True);
    }

    [Test]
    public void Check12d_GroupTitleTouch_FailsWhenConnectorCrossesGroupTitle()
    {
        var groupText = new SceneText("Group Title", 100, 150, 11.0, "#000", true, 80.0);
        var group = new SceneShape(new EntityId("G1"), 40, 130, 200, 60, "#FFF", "#000", 8, new[] { groupText }, IsGroup: true);
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 50, 250, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), new (double X, double Y)[] { (110, 50), (110, 250) }, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>(), new[] { group });
        var report = _checker.Check(scene);

        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-12d-GROUP-TITLE-TOUCH"), Is.True);
    }

    [Test]
    public void Check12e_LegendTextTouch_FailsWhenConnectorCrossesLegendText()
    {
        var legendText = new SceneText("Presentation", 100, 150, 9.0, "#000", false, 60.0);
        var legend = new SceneShape(new EntityId("legend_Presentation"), 80, 140, 100, 30, "#FFF", "#000", 4, new[] { legendText });
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 50, 250, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), new (double X, double Y)[] { (110, 50), (110, 250) }, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn }, new[] { legend });
        var report = _checker.Check(scene);

        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-12e-LEGEND-TEXT-TOUCH"), Is.True);
    }

    [Test]
    public void Check13_SharedTrack_FailsWhenTwoConnectorsOverlapCollinearly()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 50, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 250, 50, 50, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        // Two connectors between different endpoints sharing collinear track (150, 75) -> (200, 75)
        var conn1 = new SceneConnector(new EntityId("S1"), new EntityId("S2"), new (double X, double Y)[] { (100, 75), (200, 75) }, "#000", false);
        var conn2 = new SceneConnector(new EntityId("S3"), new EntityId("S4"), new (double X, double Y)[] { (150, 75), (250, 75) }, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn1, conn2 }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-13-SHARED-TRACK"), Is.True);
    }

    [Test]
    public void Check14_DetourRatio_FailsWhenConnectorExceedsRatio3()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 50, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
        var shape2 = new SceneShape(new EntityId("S2"), 250, 50, 50, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        // Start (100, 75), End (250, 75). Manhattan = 150.
        // Detour: (100, 75) -> (100, 400) -> (250, 400) -> (250, 75). Length = 325 + 150 + 325 = 800. Ratio = 5.33 > 3.0
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), new (double X, double Y)[] { (100, 75), (100, 400), (250, 400), (250, 75) }, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 500, 500, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-14-DETOUR-RATIO"), Is.True);
    }

    [Test]
    public void Check14s_SelfLoopBounds_FailsWhenSelfLoopExceeds60Px()
    {
        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());

        // Node right=150, bottom=100.
        // Self-loop extends to X=220 (70px beyond right border > 60px)
        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S1"), new (double X, double Y)[] { (150, 75), (220, 75), (220, 90), (150, 90) }, "#000", false);

        var scene = new DiagramScene("Title", "Cap", "Alt", 500, 500, new[] { shape1 }, new[] { conn }, Array.Empty<SceneShape>());
        var report = _checker.Check(scene);

        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-14s-SELF-LOOP-BOUNDS"), Is.True);
        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-14-DETOUR-RATIO"), Is.False);
    }
}
