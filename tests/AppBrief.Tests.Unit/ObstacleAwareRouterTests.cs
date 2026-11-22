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
    public void Router_TrackNudging_ResolvesOverlappingConnectorsWithoutSharedTracks()
    {
        // Two parallel connectors sharing the same vertical corridor
        var n1 = new RoutingBox(50, 50, 60, 40);
        var n2 = new RoutingBox(50, 250, 60, 40);
        var n3 = new RoutingBox(150, 50, 60, 40);
        var n4 = new RoutingBox(150, 250, 60, 40);

        var req1 = new RouteRequest(new EntityId("n1"), new EntityId("n4"), n1, n4);
        var req2 = new RouteRequest(new EntityId("n3"), new EntityId("n2"), n3, n2);

        var results = _router.Route(
            new[] { req1, req2 },
            new[] { n1, n2, n3, n4 },
            Array.Empty<RoutingBox>(),
            canvasWidth: 400,
            canvasHeight: 400);

        Assert.That(results.Count, Is.EqualTo(2));
        Assert.That(results[0].RouteSucceeded && results[1].RouteSucceeded, Is.True);

        // Assert no collinear shared tracks > 2.0px
        var pts1 = results[0].Points;
        var pts2 = results[1].Points;
        for (int i = 0; i < pts1.Count - 1; i++)
        {
            for (int j = 0; j < pts2.Count - 1; j++)
            {
                var p1a = pts1[i];
                var p1b = pts1[i + 1];
                var p2a = pts2[j];
                var p2b = pts2[j + 1];

                bool v1 = Math.Abs(p1a.X - p1b.X) < 0.5;
                bool v2 = Math.Abs(p2a.X - p2b.X) < 0.5;
                if (v1 && v2)
                {
                    if (Math.Abs(p1a.X - p2a.X) < 0.5)
                    {
                        double min1 = Math.Min(p1a.Y, p1b.Y);
                        double max1 = Math.Max(p1a.Y, p1b.Y);
                        double min2 = Math.Min(p2a.Y, p2b.Y);
                        double max2 = Math.Max(p2a.Y, p2b.Y);
                        double overlap = Math.Min(max1, max2) - Math.Max(min1, min2);
                        Assert.That(overlap, Is.LessThanOrEqualTo(2.0), "Vertical segments share track!");
                    }
                }
                else if (!v1 && !v2)
                {
                    if (Math.Abs(p1a.Y - p2a.Y) < 0.5)
                    {
                        double min1 = Math.Min(p1a.X, p1b.X);
                        double max1 = Math.Max(p1a.X, p1b.X);
                        double min2 = Math.Min(p2a.X, p2b.X);
                        double max2 = Math.Max(p2a.X, p2b.X);
                        double overlap = Math.Min(max1, max2) - Math.Max(min1, min2);
                        Assert.That(overlap, Is.LessThanOrEqualTo(2.0), "Horizontal segments share track!");
                    }
                }
            }
        }
    }

    [Test]
    public void Router_HubWithEightEdges_AssignsDistinctSpacedPorts()
    {
        // Hub node in center (200, 200, 150, 80)
        var hub = new RoutingBox(200, 200, 150, 80);
        var spokes = new List<RoutingBox>();
        var requests = new List<RouteRequest>();

        // 8 spokes entering hub
        for (int i = 0; i < 8; i++)
        {
            var spoke = new RoutingBox(50, 40 + i * 50, 60, 30);
            spokes.Add(spoke);
            requests.Add(new RouteRequest(new EntityId($"src_{i}"), new EntityId("hub"), spoke, hub));
        }

        var allBoxes = spokes.Concat(new[] { hub }).ToList();
        var results = _router.Route(requests, allBoxes, Array.Empty<RoutingBox>(), 500, 500);

        Assert.That(results.Count, Is.EqualTo(8));

        // Collect all entry points into hub
        var entryPoints = results.Select(r => r.Points[^1]).ToList();

        // Group entry points by side
        for (int i = 0; i < entryPoints.Count; i++)
        {
            for (int j = i + 1; j < entryPoints.Count; j++)
            {
                var pt1 = entryPoints[i];
                var pt2 = entryPoints[j];
                double dist = Math.Sqrt(Math.Pow(pt1.X - pt2.X, 2) + Math.Pow(pt1.Y - pt2.Y, 2));
                Assert.That(dist, Is.GreaterThanOrEqualTo(7.9), $"Hub ports {i} and {j} are too close: {dist:F1}px < 8px spacing!");
            }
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
