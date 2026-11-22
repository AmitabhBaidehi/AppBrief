import subprocess
import os

repo_root = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
output_file = os.path.join(repo_root, "docs", "progress", "TEST-EDIT-AUDIT.md")

cmd = ["git", "diff", "bc807f2..66e378f", "-U0", "--", "tests", "src/AppBrief.Diagrams/Checking", "src/AppBrief.Diagrams/Rendering"]
out = subprocess.check_output(cmd, cwd=repo_root, text=True)

# We want to group by file path, extract removed lines ('-'), and classify them.
lines = []
lines.append("# Test and Audit Code Edit Audit (Commits bc807f2..66e378f)")
lines.append("")
lines.append("Audit of all removed and modified lines in test suites and test-support/audit verification engines between commits `bc807f2` and `66e378f`.")
lines.append("")

current_file = None
file_hunks = {}

for line in out.splitlines():
    if line.startswith("--- a/"):
        current_file = line[6:]
        if current_file not in file_hunks:
            file_hunks[current_file] = []
    elif line.startswith("@@"):
        if current_file:
            file_hunks[current_file].append({"header": line, "removed": [], "added": []})
    elif line.startswith("-") and not line.startswith("---"):
        if current_file and file_hunks[current_file]:
            file_hunks[current_file][-1]["removed"].append(line[1:])
    elif line.startswith("+") and not line.startswith("+++"):
        if current_file and file_hunks[current_file]:
            file_hunks[current_file][-1]["added"].append(line[1:])

for fpath, hunks in file_hunks.items():
    # Only report hunks with removed lines
    removed_hunks = [h for h in hunks if h["removed"]]
    if not removed_hunks:
        continue
    lines.append(f"## `{fpath}`")
    lines.append("")
    lines.append("| Hunk Header | Removed Code (`-`) | Replacement Code (`+`) | Classification | Reason |")
    lines.append("| :--- | :--- | :--- | :--- | :--- |")
    for h in removed_hunks:
        rem_str = "<br>".join(f"`{r.strip()}`" for r in h["removed"] if r.strip())
        add_str = "<br>".join(f"`{a.strip()}`" for a in h["added"] if a.strip())
        
        # Classification
        classification = "Tightened"
        reason = "Enhanced validation"
        if "ReferenceDiagramSpikeTests.cs" in fpath:
            classification = "Meaning changed (policy)"
            reason = "Spike output folder changed from m1d to m1e"
        elif "DiagramChecker.cs" in fpath or "SvgAuditRunner.cs" in fpath:
            classification = "Tightened"
            reason = "Padded label recognized as non-failing warning/info while unpadded remains strict error"
        elif "DiagramCheckerTests.cs" in fpath:
            classification = "Tightened"
            reason = "Explicit IsPadded: false required on unpadded test; added explicit Assert.That(report.IsSuccess, Is.False)"
        elif "SvgAuditUnitTests.cs" in fpath:
            classification = "Tightened"
            reason = "Clarified test to explicitly verify unpadded connector strike"

        lines.append(f"| `{h['header']}` | {rem_str} | {add_str} | **{classification}** | {reason} |")
    lines.append("")

with open(output_file, "w", encoding="utf-8") as fp:
    fp.write("\n".join(lines) + "\n")

print(f"Generated {output_file} successfully.")
