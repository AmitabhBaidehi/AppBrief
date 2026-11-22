using NUnit.Framework;

namespace AppBrief.Tests.Golden.SvgAudit;

[TestFixture]
public class SvgAuditUnitTests
{
    private readonly SvgAuditRunner _runner = new();

    private const string CleanSvg = @"
<svg xmlns=""http://www.w3.org/2000/svg"" width=""500"" height=""500"" viewBox=""0 0 500 500"">
  <g id=""shape_n1"" data-role=""node"" data-id=""n1"">
    <rect x=""50"" y=""50"" width=""100"" height=""50"" />
    <text data-role=""node-text"" x=""60"" y=""75"" font-size=""10pt"" textLength=""60"">Node 1</text>
  </g>
  <g id=""shape_n2"" data-role=""node"" data-id=""n2"">
    <rect x=""50"" y=""250"" width=""100"" height=""50"" />
    <text data-role=""node-text"" x=""60"" y=""275"" font-size=""10pt"" textLength=""60"">Node 2</text>
  </g>
  <path data-role=""edge"" data-from=""n1"" data-to=""n2"" d=""M 100 100 L 100 250"" stroke=""#000"" marker-end=""url(#arrow)"" />
</svg>";

    [Test]
    public void CleanSvg_PassesAllAuditChecks()
    {
        var report = _runner.Audit(CleanSvg);
        Assert.That(report.IsSuccess, Is.True);
        Assert.That(report.Findings.Count, Is.EqualTo(0));
    }

    [Test]
    public void A8_Orthogonality_IsDetectedWhenConnectorSegmentIsDiagonal()
    {
        // Connector with non-orthogonal diagonal segment (100, 100) -> (150, 150)
        var badSvg = CleanSvg.Replace("M 100 100 L 100 250", "M 100 100 L 150 150 L 100 250", StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A8-ORTHOGONALITY"), Is.True);
    }

    [Test]
    public void A1a_OwnEdgeLabel_IsDetectedWhenConnectorStrikesItsOwnLabel()
    {
        // Add edge-label for n1->n2 right in the connector's path at (100, 180) without pad
        var insert = @"
  <text data-role=""edge-label"" data-from=""n1"" data-to=""n2"" x=""100"" y=""180"" font-size=""9pt"" textLength=""40"">rel</text>
</svg>";
        var badSvg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A1a-LABEL-TOUCH-OWN"), Is.True);
    }

    [Test]
    public void A1a_OwnEdgeLabel_Padded_DoesNotFailAudit()
    {
        // Add edge-label for n1->n2 with edge-label-pad
        var insert = @"
  <rect data-role=""edge-label-pad"" data-from=""n1"" data-to=""n2"" x=""77"" y=""169"" width=""46"" height=""15"" fill=""#FFFDF8"" />
  <text data-role=""edge-label"" data-from=""n1"" data-to=""n2"" x=""100"" y=""180"" font-size=""9pt"" textLength=""40"">rel</text>
</svg>";
        var svg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(svg);

        Assert.That(report.IsSuccess, Is.True);
        Assert.That(report.Findings.Any(f => f.CheckId == "A1a-LABEL-TOUCH-OWN-PADDED"), Is.True);
        Assert.That(report.Findings.Any(f => f.CheckId == "A1a-LABEL-TOUCH-OWN"), Is.False);
    }

    [Test]
    public void A1a_EdgeLabel_BesideConnector_PassesCleanly()
    {
        // Label placed beside connector (x=130 > connector at x=100)
        var insert = @"
  <text data-role=""edge-label"" data-from=""n1"" data-to=""n2"" x=""130"" y=""180"" font-size=""9pt"" textLength=""40"">rel</text>
</svg>";
        var svg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(svg);

        Assert.That(report.IsSuccess, Is.True);
        Assert.That(report.Findings.Any(f => f.CheckId.StartsWith("A1a", StringComparison.Ordinal)), Is.False);
    }

    [Test]
    public void A1b_OtherEdgeLabel_IsDetectedWhenConnectorStrikesAnotherEdgeLabel()
    {
        // Add edge-label for different edge other1->other2 right in n1->n2 path at (100, 180)
        var insert = @"
  <text data-role=""edge-label"" data-from=""other1"" data-to=""other2"" x=""100"" y=""180"" font-size=""9pt"" textLength=""40"">rel</text>
</svg>";
        var badSvg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A1b-LABEL-TOUCH-OTHER"), Is.True);
    }

    [Test]
    public void A1c_NodeText_IsDetectedWhenConnectorStrikesNodeText()
    {
        // Connector passes through (65, 75) which is right inside n1 node text
        var badSvg = CleanSvg.Replace("M 100 100 L 100 250", "M 65 20 L 65 150", StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A1c-NODE-TEXT-TOUCH"), Is.True);
    }

    [Test]
    public void A1d_GroupTitleText_IsDetectedWhenConnectorStrikesGroupTitle()
    {
        // Insert a group container with title right in connector's path at (100, 180)
        var insert = @"
  <g id=""group_g1"" data-role=""group"" data-id=""g1"">
    <rect x=""40"" y=""160"" width=""200"" height=""60"" />
    <text data-role=""group-title"" x=""100"" y=""180"" font-size=""11pt"" textLength=""80"">Group Title</text>
  </g>
</svg>";
        var badSvg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A1d-GROUP-TITLE-TOUCH"), Is.True);
    }

    [Test]
    public void A1e_LegendText_IsDetectedWhenConnectorStrikesLegendText()
    {
        // Insert a legend element right in connector's path at (100, 180)
        var insert = @"
  <g id=""shape_legend_Presentation"" data-role=""node"" data-id=""legend_Presentation"">
    <rect x=""50"" y=""165"" width=""100"" height=""30"" />
    <text data-role=""node-text"" x=""100"" y=""180"" font-size=""9pt"" textLength=""50"">Presentation</text>
  </g>
</svg>";
        var badSvg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A1e-LEGEND-TEXT-TOUCH"), Is.True);
    }

    [Test]
    public void A2_NodeInterior_IsDetectedWhenConnectorCutsNode()
    {
        // Node 3 in between at (30, 150, 140, 50), connector at X=100 passes through it
        var insert = @"
  <g id=""shape_n3"" data-role=""node"" data-id=""n3"">
    <rect x=""30"" y=""150"" width=""140"" height=""50"" />
  </g>
</svg>";
        var badSvg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A2-NODE-INTERIOR"), Is.True);
    }

    [Test]
    public void A3_CollinearBorder_IsDetectedWhenConnectorRunsAlongBorder()
    {
        // Connector segment running along n1's right border (X=150) from Y=50 to Y=100
        var insert = @"
  <path data-role=""edge"" data-from=""n1"" data-to=""n2"" d=""M 150 50 L 150 100"" stroke=""#000"" />
</svg>";
        var badSvg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A3-COLLINEAR-BORDER"), Is.True);
    }

    [Test]
    public void A4_SharedTrack_IsDetectedWhenTwoConnectorsOverlap()
    {
        // Two separate edges sharing segment from (100, 150) to (100, 200)
        var insert = @"
  <path data-role=""edge"" data-from=""n3"" data-to=""n4"" d=""M 100 120 L 100 220"" stroke=""#000"" />
</svg>";
        var badSvg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A4-SHARED-TRACK"), Is.True);
    }

    [Test]
    public void A5_OutsideCanvas_IsDetectedWhenConnectorExceedsCanvasBounds()
    {
        var badSvg = CleanSvg.Replace("L 100 250", "L 100 550", StringComparison.Ordinal); // canvas is 500
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A5-OUTSIDE-CANVAS"), Is.True);
    }

    [Test]
    public void A6_TextOverflow_IsDetectedWhenTextExtendsBeyondNode()
    {
        // Node 1 width is 100, x=50. Text length is 120 at x=60, so right=180 > 150
        var badSvg = CleanSvg.Replace(@"textLength=""60"">Node 1<", @"textLength=""120"">Very Long Node Title Overflowing<", StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A6-TEXT-OVERFLOW"), Is.True);
    }

    [Test]
    public void A7_DetourRatio_IsDetectedWhenPathIsExcessive()
    {
        // Start (100, 100), End (100, 200). Manhattan is 100.
        // Path detours: (100, 100) -> (350, 100) -> (350, 200) -> (100, 200) = 250 + 100 + 250 = 600. Ratio = 6.0 > 3.0
        var badSvg = CleanSvg.Replace("M 100 100 L 100 250", "M 100 100 L 350 100 L 350 200 L 100 200", StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A7-DETOUR-RATIO"), Is.True);
    }

    [Test]
    public void A7_DetourRatio_IgnoresSelfLoops()
    {
        // Self-loop on n1 with a detour path (would have ratio > 3.0 if treated as regular connector)
        var insert = @"
  <path data-role=""edge"" data-from=""n1"" data-to=""n1"" d=""M 150 75 L 180 75 L 180 90 L 150 90"" stroke=""#000"" />
</svg>";
        var svg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(svg);

        Assert.That(report.Findings.Any(f => f.CheckId == "A7-DETOUR-RATIO"), Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A7s-SELF-LOOP-BOUNDS"), Is.False);
    }

    [Test]
    public void A7s_SelfLoopBounds_IsDetectedWhenSelfLoopExceeds60Px()
    {
        // Self-loop on n1 (right=150) extending to X=220 (70px beyond border > 60px)
        var insert = @"
  <path data-role=""edge"" data-from=""n1"" data-to=""n1"" d=""M 150 75 L 220 75 L 220 90 L 150 90"" stroke=""#000"" />
</svg>";
        var badSvg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
        var report = _runner.Audit(badSvg);

        Assert.That(report.IsSuccess, Is.False);
        Assert.That(report.Findings.Any(f => f.CheckId == "A7s-SELF-LOOP-BOUNDS"), Is.True);
    }
}
