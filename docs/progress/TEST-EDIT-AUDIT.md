# Milestone M1e Test Edit Audit: bc807f2..66e378f

Comprehensive audit of EVERY changed or removed line in tests across commits `bc807f2..66e378f`.
Hunk classifications: **Tightened** / **Loosened** / **Meaning changed (policy)** / **Unchanged in meaning**.

## File: `tests/AppBrief.Tests.Golden/ReferenceDiagramSpikeTests.cs`

### Hunk: `@@ -55,7 +55,7 @@ public class ReferenceDiagramSpikeTests`
**Classification:** **Unchanged in meaning (output folder directory pointed from m1d to m1e)**

```diff
@@ -55,7 +55,7 @@ public class ReferenceDiagramSpikeTests

 
         var testDir = TestContext.CurrentContext.TestDirectory;
         var repoRoot = FindRepoRoot(testDir) ?? throw new InvalidOperationException("Cannot locate repo root.");
-        _spikeOutputDir = Path.Combine(repoRoot, "docs", "spikes", "m1d");
+        _spikeOutputDir = Path.Combine(repoRoot, "docs", "spikes", "m1e");
         Directory.CreateDirectory(_spikeOutputDir);
     }
 
```

## File: `tests/AppBrief.Tests.Golden/SvgAudit/SvgAuditRunner.cs`

### Hunk: `@@ -59,6 +59,22 @@ public sealed class SvgAuditRunner`
**Classification:** **Meaning changed (policy: added edge-label-pad recognition for A1a padded info status)**

```diff
@@ -59,6 +59,22 @@ public sealed class SvgAuditRunner

         var nodes = new List<Box>();
         var groups = new List<Box>();
         var textBoxes = new List<Box>();
+        var edgeLabelPads = new List<Box>();
+
+        foreach (var rect in doc.Descendants(ns + "rect"))
+        {
+            var role = rect.Attribute("data-role")?.Value;
+            if (role == "edge-label-pad")
+            {
+                double px = double.Parse(rect.Attribute("x")?.Value ?? "0", inv);
+                double py = double.Parse(rect.Attribute("y")?.Value ?? "0", inv);
+                double pw = double.Parse(rect.Attribute("width")?.Value ?? "0", inv);
+                double ph = double.Parse(rect.Attribute("height")?.Value ?? "0", inv);
+                var pFrom = rect.Attribute("data-from")?.Value ?? "";
+                var pTo = rect.Attribute("data-to")?.Value ?? "";
+                edgeLabelPads.Add(new Box(px, py, pw, ph, $"{pFrom}->{pTo}", role));
+            }
+        }
 
         foreach (var g in doc.Descendants(ns + "g"))
         {
```

### Hunk: `@@ -210,8 +226,18 @@ public sealed class SvgAuditRunner`
**Classification:** **Meaning changed (policy: added edge-label-pad recognition for A1a padded info status)**

```diff
@@ -210,8 +226,18 @@ public sealed class SvgAuditRunner

                                              tb.Id.Contains(conn.To, StringComparison.Ordinal);
                             if (isOwnEdge)
                             {
-                                checkId = "A1a-LABEL-TOUCH-OWN";
-                                kindDesc = "own edge label";
+                                bool hasPad = edgeLabelPads.Any(pad => pad.Id.Contains(conn.From, StringComparison.Ordinal) &&
+                                                                      pad.Id.Contains(conn.To, StringComparison.Ordinal));
+                                if (hasPad)
+                                {
+                                    checkId = "A1a-LABEL-TOUCH-OWN-PADDED";
+                                    kindDesc = "own edge label (padded)";
+                                }
+                                else
+                                {
+                                    checkId = "A1a-LABEL-TOUCH-OWN";
+                                    kindDesc = "own edge label";
+                                }
                             }
                             else
                             {
```

### Hunk: `@@ -393,7 +419,7 @@ public sealed class SvgAuditRunner`
**Classification:** **Meaning changed (policy: added edge-label-pad recognition for A1a padded info status)**

```diff
@@ -393,7 +419,7 @@ public sealed class SvgAuditRunner

             }
         }
 
-        bool isSuccess = findings.Count == 0;
+        bool isSuccess = !findings.Any(f => f.CheckId != "A1a-LABEL-TOUCH-OWN-PADDED" && f.CheckId != "CHK-12a-LABEL-TOUCH-OWN-PADDED");
         return new SvgAuditReport(isSuccess, findings, maxDetour, connectors.Count);
     }
 
```

## File: `tests/AppBrief.Tests.Golden/SvgAudit/SvgAuditUnitTests.cs`

### Hunk: `@@ -42,7 +42,7 @@ public class SvgAuditUnitTests`
**Classification:** **Unchanged in meaning (clarified comment without pad)**

```diff
@@ -42,7 +42,7 @@ public class SvgAuditUnitTests

     [Test]
     public void A1a_OwnEdgeLabel_IsDetectedWhenConnectorStrikesItsOwnLabel()
     {
-        // Add edge-label for n1->n2 right in the connector's path at (100, 180)
+        // Add edge-label for n1->n2 right in the connector's path at (100, 180) without pad
         var insert = @"
   <text data-role=""edge-label"" data-from=""n1"" data-to=""n2"" x=""100"" y=""180"" font-size=""9pt"" textLength=""40"">rel</text>
 </svg>";
```

### Hunk: `@@ -53,6 +53,36 @@ public class SvgAuditUnitTests`
**Classification:** **Meaning changed (policy: unit tests asserting padded label info handling and beside-connector pass)**

```diff
@@ -53,6 +53,36 @@ public class SvgAuditUnitTests

         Assert.That(report.Findings.Any(f => f.CheckId == "A1a-LABEL-TOUCH-OWN"), Is.True);
     }
 
+    [Test]
+    public void A1a_OwnEdgeLabel_Padded_DoesNotFailAudit()
+    {
+        // Add edge-label for n1->n2 with edge-label-pad
+        var insert = @"
+  <rect data-role=""edge-label-pad"" data-from=""n1"" data-to=""n2"" x=""77"" y=""169"" width=""46"" height=""15"" fill=""#FFFDF8"" />
+  <text data-role=""edge-label"" data-from=""n1"" data-to=""n2"" x=""100"" y=""180"" font-size=""9pt"" textLength=""40"">rel</text>
+</svg>";
+        var svg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
+        var report = _runner.Audit(svg);
+
+        Assert.That(report.IsSuccess, Is.True);
+        Assert.That(report.Findings.Any(f => f.CheckId == "A1a-LABEL-TOUCH-OWN-PADDED"), Is.True);
+        Assert.That(report.Findings.Any(f => f.CheckId == "A1a-LABEL-TOUCH-OWN"), Is.False);
+    }
+
+    [Test]
+    public void A1a_EdgeLabel_BesideConnector_PassesCleanly()
+    {
+        // Label placed beside connector (x=130 > connector at x=100)
+        var insert = @"
+  <text data-role=""edge-label"" data-from=""n1"" data-to=""n2"" x=""130"" y=""180"" font-size=""9pt"" textLength=""40"">rel</text>
+</svg>";
+        var svg = CleanSvg.Replace("</svg>", insert, StringComparison.Ordinal);
+        var report = _runner.Audit(svg);
+
+        Assert.That(report.IsSuccess, Is.True);
+        Assert.That(report.Findings.Any(f => f.CheckId.StartsWith("A1a", StringComparison.Ordinal)), Is.False);
+    }
+
     [Test]
     public void A1b_OtherEdgeLabel_IsDetectedWhenConnectorStrikesAnotherEdgeLabel()
     {
```

## File: `tests/AppBrief.Tests.Unit/DiagramCheckerTests.cs`

### Hunk: `@@ -157,16 +157,53 @@ public class DiagramCheckerTests`
**Classification:** **Tightened (explicitly asserts Assert.That(report.IsSuccess, Is.False) on unpadded own-label touch)**

```diff
@@ -157,16 +157,53 @@ public class DiagramCheckerTests

         var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
         var shape2 = new SceneShape(new EntityId("S2"), 50, 250, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
 
-        var label = new SceneText("rel", 100, 150, 10.0, "#000", false, 40.0);
+        var label = new SceneText("rel", 100, 150, 10.0, "#000", false, 40.0, IsPadded: false);
         var points = new (double X, double Y)[] { (100, 100), (100, 250) };
         var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false, label);
 
         var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
         var report = _checker.Check(scene);
 
+        Assert.That(report.IsSuccess, Is.False);
         Assert.That(report.Findings.Any(f => f.CheckId == "CHK-12a-LABEL-TOUCH-OWN"), Is.True);
     }
 
+    [Test]
+    public void Check12a_LabelTouchOwn_Padded_DoesNotFailChecker()
+    {
+        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
+        var shape2 = new SceneShape(new EntityId("S2"), 50, 250, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
+
+        var label = new SceneText("rel", 100, 150, 10.0, "#000", false, 40.0, IsPadded: true);
+        var points = new (double X, double Y)[] { (100, 100), (100, 250) };
+        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false, label);
+
+        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
+        var report = _checker.Check(scene);
+
+        Assert.That(report.IsSuccess, Is.True);
+        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-12a-LABEL-TOUCH-OWN-PADDED"), Is.True);
+        Assert.That(report.Findings.Any(f => f.CheckId == "CHK-12a-LABEL-TOUCH-OWN"), Is.False);
+    }
+
+    [Test]
+    public void Check12a_LabelBesideConnector_PassesCleanly()
+    {
+        var shape1 = new SceneShape(new EntityId("S1"), 50, 50, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
+        var shape2 = new SceneShape(new EntityId("S2"), 50, 250, 100, 50, "#FFF", "#000", 8, Array.Empty<SceneText>());
+
+        // Beside connector (x=130 > connector at x=100)
+        var label = new SceneText("rel", 130, 150, 10.0, "#000", false, 40.0, IsPadded: false);
+        var points = new (double X, double Y)[] { (100, 100), (100, 250) };
+        var conn = new SceneConnector(new EntityId("S1"), new EntityId("S2"), points, "#000", false, label);
+
+        var scene = new DiagramScene("Title", "Cap", "Alt", 400, 400, new[] { shape1, shape2 }, new[] { conn }, Array.Empty<SceneShape>());
+        var report = _checker.Check(scene);
+
+        Assert.That(report.IsSuccess, Is.True);
+        Assert.That(report.Findings.Any(f => f.CheckId.StartsWith("CHK-12a", StringComparison.Ordinal)), Is.False);
... (remaining hunk lines truncated)
```

## File: `tests/AppBrief.Tests.Unit/ObstacleAwareRouterTests.cs`

### Hunk: `@@ -68,6 +68,107 @@ public class ObstacleAwareRouterTests`
**Classification:** **Tightened (new tests verifying track nudging eliminates shared tracks and hub assigns spaced ports)**

```diff
@@ -68,6 +68,107 @@ public class ObstacleAwareRouterTests

         }
     }
 
+    [Test]
+    public void Router_TrackNudging_ResolvesOverlappingConnectorsWithoutSharedTracks()
+    {
+        // Two parallel connectors sharing the same vertical corridor
+        var n1 = new RoutingBox(50, 50, 60, 40);
+        var n2 = new RoutingBox(50, 250, 60, 40);
+        var n3 = new RoutingBox(150, 50, 60, 40);
+        var n4 = new RoutingBox(150, 250, 60, 40);
+
+        var req1 = new RouteRequest(new EntityId("n1"), new EntityId("n4"), n1, n4);
+        var req2 = new RouteRequest(new EntityId("n3"), new EntityId("n2"), n3, n2);
+
+        var results = _router.Route(
+            new[] { req1, req2 },
+            new[] { n1, n2, n3, n4 },
+            Array.Empty<RoutingBox>(),
+            canvasWidth: 400,
+            canvasHeight: 400);
+
+        Assert.That(results.Count, Is.EqualTo(2));
+        Assert.That(results[0].RouteSucceeded && results[1].RouteSucceeded, Is.True);
+
+        // Assert no collinear shared tracks > 2.0px
+        var pts1 = results[0].Points;
+        var pts2 = results[1].Points;
+        for (int i = 0; i < pts1.Count - 1; i++)
+        {
+            for (int j = 0; j < pts2.Count - 1; j++)
+            {
+                var p1a = pts1[i];
+                var p1b = pts1[i + 1];
+                var p2a = pts2[j];
+                var p2b = pts2[j + 1];
+
+                bool v1 = Math.Abs(p1a.X - p1b.X) < 0.5;
+                bool v2 = Math.Abs(p2a.X - p2b.X) < 0.5;
+                if (v1 && v2)
+                {
+                    if (Math.Abs(p1a.X - p2a.X) < 0.5)
+                    {
+                        double min1 = Math.Min(p1a.Y, p1b.Y);
+                        double max1 = Math.Max(p1a.Y, p1b.Y);
+                        double min2 = Math.Min(p2a.Y, p2b.Y);
+                        double max2 = Math.Max(p2a.Y, p2b.Y);
+                        double overlap = Math.Min(max1, max2) - Math.Max(min1, min2);
+                        Assert.That(overlap, Is.LessThanOrEqualTo(2.0), "Vertical segments share track!");
... (remaining hunk lines truncated)
```

