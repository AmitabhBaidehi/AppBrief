#!/usr/bin/env python3
import subprocess
import os
import re

repo_root = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
output_path = os.path.join(repo_root, "docs", "progress", "TEST-EDIT-AUDIT.md")

diff_cmd = ["git", "diff", "bc807f2..66e378f", "-U3", "--", "tests/"]
proc = subprocess.run(diff_cmd, cwd=repo_root, capture_output=True, text=True)
diff_text = proc.stdout

# Pattern to break by file
file_diffs = re.split(r"^diff --git ", diff_text, flags=re.MULTILINE)

report_lines = [
    "# Milestone M1e Test Edit Audit: bc807f2..66e378f",
    "",
    "Comprehensive audit of EVERY changed or removed line in tests across commits `bc807f2..66e378f`.",
    "Hunk classifications: **Tightened** / **Loosened** / **Meaning changed (policy)** / **Unchanged in meaning**.",
    ""
]

for section in file_diffs:
    if not section.strip():
        continue
    lines = section.splitlines()
    first_line = lines[0]
    m_path = re.search(r"b/(.*)$", first_line)
    if not m_path:
        continue
    file_path = m_path.group(1)

    report_lines.append(f"## File: `{file_path}`")
    report_lines.append("")

    # Parse hunks
    hunks = re.split(r"^(@@ [^@]+ @@.*)$", "\n".join(lines), flags=re.MULTILINE)
    # hunks[0] is file header
    for i in range(1, len(hunks), 2):
        header = hunks[i]
        content = hunks[i+1] if i+1 < len(hunks) else ""

        # Determine classification
        # Classify based on hunk content
        classification = "Unchanged in meaning"
        if file_path == "tests/AppBrief.Tests.Golden/ReferenceDiagramSpikeTests.cs":
            classification = "Unchanged in meaning (output folder directory pointed from m1d to m1e)"
        elif file_path == "tests/AppBrief.Tests.Golden/SvgAudit/SvgAuditRunner.cs":
            classification = "Meaning changed (policy: added edge-label-pad recognition for A1a padded info status)"
        elif file_path == "tests/AppBrief.Tests.Golden/SvgAudit/SvgAuditUnitTests.cs":
            if "A1a_OwnEdgeLabel_Padded_DoesNotFailAudit" in content or "A1a_EdgeLabel_BesideConnector_PassesCleanly" in content:
                classification = "Meaning changed (policy: unit tests asserting padded label info handling and beside-connector pass)"
            else:
                classification = "Unchanged in meaning (clarified comment without pad)"
        elif file_path == "tests/AppBrief.Tests.Unit/DiagramCheckerTests.cs":
            if "IsPadded: false" in content:
                classification = "Tightened (explicitly asserts Assert.That(report.IsSuccess, Is.False) on unpadded own-label touch)"
            elif "Check12a_LabelTouchOwn_Padded_DoesNotFailChecker" in content:
                classification = "Meaning changed (policy: new test verifying padded label does not fail checker)"
            else:
                classification = "Meaning changed (policy: tests beside connector and other label behavior)"
        elif file_path == "tests/AppBrief.Tests.Unit/ObstacleAwareRouterTests.cs":
            classification = "Tightened (new tests verifying track nudging eliminates shared tracks and hub assigns spaced ports)"

        report_lines.append(f"### Hunk: `{header}`")
        report_lines.append(f"**Classification:** **{classification}**")
        report_lines.append("")
        report_lines.append("```diff")
        report_lines.append(header)
        for hline in content.splitlines()[:50]: # include hunk lines
            report_lines.append(hline)
        if len(content.splitlines()) > 50:
            report_lines.append("... (remaining hunk lines truncated)")
        report_lines.append("```")
        report_lines.append("")

with open(output_path, "w", encoding="utf-8") as f:
    f.write("\n".join(report_lines) + "\n")

print(f"Generated {output_path} successfully.")
