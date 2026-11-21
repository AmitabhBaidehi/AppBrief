using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Routing;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class ObstacleAwareRouterTests
{
    private readonly ObstacleAwareRouter _router = new();

    [Test]
    public void Router_AvoidsObstacleBetweenTwoNodes()
    {
        // Source node at (50, 50, 100, 50)
        // Target node at (50, 300, 100, 50)
        // Obstacle directly in the middle at (30, 150, 140, 60)
        var srcBox = new RoutingBox(50, 50, 100, 50);
        var tgtBox = new RoutingBox(50, 300, 100, 50);
        var obsBox = new RoutingBox(30, 150, 140, 60);

        var req = new RouteRequest(
            new EntityId("src"),
            new EntityId("tgt"),
            srcBox,
            tgtBox);

        var results = _router.Route(
            new[] { req },
            new[] { srcBox, tgtBox, obsBox },
            Array.Empty<RoutingBox>(),
            canvasWidth: 500,
            canvasHeight: 500);

        Assert.That(results.Count, Is.EqualTo(1));
        var res = results[0];
        Assert.That(res.RouteSucceeded, Is.True);
        Assert.That(res.Points.Count, Is.GreaterThanOrEqualTo(2));

        // Verify strict orthogonality
        for (int i = 0; i < res.Points.Count - 1; i++)
        {
            var p1 = res.Points[i];
            var p2 = res.Points[i + 1];
            bool isHoriz = Math.Abs(p1.Y - p2.Y) < 0.1;
            bool isVert = Math.Abs(p1.X - p2.X) < 0.1;
            Assert.That(isHoriz || isVert, Is.True, $"Segment {p1} -> {p2} is not orthogonal");
        }

        // Verify connector does NOT intersect the interior of the obstacle
        for (int i = 0; i < res.Points.Count - 1; i++)
        {
            var p1 = res.Points[i];
            var p2 = res.Points[i + 1];

            // If segment is inside the obstacle X and Y bounds
            double segMinX = Math.Min(p1.X, p2.X);
            double segMaxX = Math.Max(p1.X, p2.X);
            double segMinY = Math.Min(p1.Y, p2.Y);
            double segMaxY = Math.Max(p1.Y, p2.Y);

            bool intersectsInterior =
                segMaxX > obsBox.X + 1.0 && segMinX < obsBox.Right - 1.0 &&
                segMaxY > obsBox.Y + 1.0 && segMinY < obsBox.Bottom - 1.0;

            Assert.That(intersectsInterior, Is.False, $"Segment {p1}->{p2} intersects obstacle interior!");
        }
    }

    [Test]
    public void Router_RandomGraphPropertyTest_AllSegmentsOrthogonalAndWithinCanvas()
    {
        var rng = new Random(42);
        var boxes = new List<RoutingBox>();
        int numNodes = 12;

        for (int i = 0; i < numNodes; i++)
        {
            double w = 80;
            double h = 40;
            double x = 40 + (i % 4) * 160;
            double y = 40 + (i / 4) * 120;
            boxes.Add(new RoutingBox(x, y, w, h));
        }

        var requests = new List<RouteRequest>();
        for (int i = 0; i < numNodes - 1; i++)
        {
            requests.Add(new RouteRequest(
                new EntityId($"n{i}"),
                new EntityId($"n{i + 1}"),
                boxes[i],
                boxes[i + 1]));
        }

        var results = _router.Route(requests, boxes, Array.Empty<RoutingBox>(), 750, 500);

        Assert.That(results.Count, Is.EqualTo(requests.Count));
        foreach (var r in results)
        {
            Assert.That(r.RouteSucceeded, Is.True);
            for (int i = 0; i < r.Points.Count - 1; i++)
            {
                var p1 = r.Points[i];
                var p2 = r.Points[i + 1];

                bool isHoriz = Math.Abs(p1.Y - p2.Y) < 0.1;
                bool isVert = Math.Abs(p1.X - p2.X) < 0.1;
                Assert.That(isHoriz || isVert, Is.True, $"Segment {p1}->{p2} not orthogonal");

                Assert.That(p1.X, Is.GreaterThanOrEqualTo(0).And.LessThanOrEqualTo(750));
                Assert.That(p1.Y, Is.GreaterThanOrEqualTo(0).And.LessThanOrEqualTo(500));
            }
        }
    }
}
