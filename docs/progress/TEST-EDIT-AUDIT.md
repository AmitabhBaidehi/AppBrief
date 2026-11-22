# Test and Audit Code Edit Audit (Commits bc807f2..66e378f)

Audit of all removed and modified lines in test suites and test-support/audit verification engines between commits `bc807f2` and `66e378f`.

## `src/AppBrief.Diagrams/Checking/DiagramChecker.cs`

| Hunk Header | Removed Code (`-`) | Replacement Code (`+`) | Classification | Reason |
| :--- | :--- | :--- | :--- | :--- |
| `@@ -334,8 +334,19 @@ public sealed class DiagramChecker` | `string chkId = isOwnEdge ? "CHK-12a-LABEL-TOUCH-OWN" : "CHK-12b-LABEL-TOUCH-OTHER";`<br>`string kindDesc = isOwnEdge ? "its own edge label" : $"edge label of '{otherConn.SourceId.Value}->{otherConn.TargetId.Value}'";`<br>`findings.Add(new CheckFinding(`<br>`chkId,`<br>`CheckSeverity.Error,`<br>`new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", $"{otherConn.SourceId.Value}->{otherConn.TargetId.Value}", lbl.Text },`<br>`$"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' touches {kindDesc} '{lbl.Text}'."));` | `if (isOwnEdge && lbl.IsPadded)`<br>`{`<br>`findings.Add(new CheckFinding(`<br>`"CHK-12a-LABEL-TOUCH-OWN-PADDED",`<br>`CheckSeverity.Warning,`<br>`new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", lbl.Text },`<br>`$"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' sits on its own padded edge label '{lbl.Text}'."));`<br>`}`<br>`else`<br>`{`<br>`string chkId = isOwnEdge ? "CHK-12a-LABEL-TOUCH-OWN" : "CHK-12b-LABEL-TOUCH-OTHER";`<br>`string kindDesc = isOwnEdge ? "its own edge label" : $"edge label of '{otherConn.SourceId.Value}->{otherConn.TargetId.Value}'";`<br>`findings.Add(new CheckFinding(`<br>`chkId,`<br>`CheckSeverity.Error,`<br>`new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", $"{otherConn.SourceId.Value}->{otherConn.TargetId.Value}", lbl.Text },`<br>`$"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' touches {kindDesc} '{lbl.Text}'."));`<br>`}` | **Tightened** | Padded label recognized as non-failing warning/info while unpadded remains strict error |

## `tests/AppBrief.Tests.Golden/ReferenceDiagramSpikeTests.cs`

| Hunk Header | Removed Code (`-`) | Replacement Code (`+`) | Classification | Reason |
| :--- | :--- | :--- | :--- | :--- |
| `@@ -58 +58 @@ public class ReferenceDiagramSpikeTests` | `_spikeOutputDir = Path.Combine(repoRoot, "docs", "spikes", "m1d");` | `_spikeOutputDir = Path.Combine(repoRoot, "docs", "spikes", "m1e");` | **Meaning changed (policy)** | Spike output folder changed from m1d to m1e |

## `tests/AppBrief.Tests.Golden/SvgAudit/SvgAuditRunner.cs`

| Hunk Header | Removed Code (`-`) | Replacement Code (`+`) | Classification | Reason |
| :--- | :--- | :--- | :--- | :--- |
| `@@ -213,2 +229,12 @@ public sealed class SvgAuditRunner` | `checkId = "A1a-LABEL-TOUCH-OWN";`<br>`kindDesc = "own edge label";` | `bool hasPad = edgeLabelPads.Any(pad => pad.Id.Contains(conn.From, StringComparison.Ordinal) &&`<br>`pad.Id.Contains(conn.To, StringComparison.Ordinal));`<br>`if (hasPad)`<br>`{`<br>`checkId = "A1a-LABEL-TOUCH-OWN-PADDED";`<br>`kindDesc = "own edge label (padded)";`<br>`}`<br>`else`<br>`{`<br>`checkId = "A1a-LABEL-TOUCH-OWN";`<br>`kindDesc = "own edge label";`<br>`}` | **Tightened** | Padded label recognized as non-failing warning/info while unpadded remains strict error |
| `@@ -396 +422 @@ public sealed class SvgAuditRunner` | `bool isSuccess = findings.Count == 0;` | `bool isSuccess = !findings.Any(f => f.CheckId != "A1a-LABEL-TOUCH-OWN-PADDED" && f.CheckId != "CHK-12a-LABEL-TOUCH-OWN-PADDED");` | **Tightened** | Padded label recognized as non-failing warning/info while unpadded remains strict error |

## `tests/AppBrief.Tests.Golden/SvgAudit/SvgAuditUnitTests.cs`

| Hunk Header | Removed Code (`-`) | Replacement Code (`+`) | Classification | Reason |
| :--- | :--- | :--- | :--- | :--- |
| `@@ -45 +45 @@ public class SvgAuditUnitTests` | `// Add edge-label for n1->n2 right in the connector's path at (100, 180)` | `// Add edge-label for n1->n2 right in the connector's path at (100, 180) without pad` | **Tightened** | Clarified test to explicitly verify unpadded connector strike |

## `tests/AppBrief.Tests.Unit/DiagramCheckerTests.cs`

| Hunk Header | Removed Code (`-`) | Replacement Code (`+`) | Classification | Reason |
| :--- | :--- | :--- | :--- | :--- |
| `@@ -160 +160 @@ public class DiagramCheckerTests` | `var label = new SceneText("rel", 100, 150, 10.0, "#000", false, 40.0);` | `var label = new SceneText("rel", 100, 150, 10.0, "#000", false, 40.0, IsPadded: false);` | **Tightened** | Explicit IsPadded: false required on unpadded test; added explicit Assert.That(report.IsSuccess, Is.False) |

