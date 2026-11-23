using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Traceability;

/// <summary>
/// Structural guards for the Phase-1 traceability table (AGENTS rule 3: a row may only say Done when a passing
/// asserting test exists). These tests fail when the CSV is hand-edited into a malformed shape or cites a test
/// fixture that does not exist.
/// </summary>
[TestFixture]
public class TraceabilityCsvTests
{
    private static readonly string[] AllowedStatuses = { "Done", "Partial", "Not started", "Parked" };

    [Test]
    public void EveryRow_HasExactlyFiveFields_UniqueIds_AndAllowedStatus()
    {
        var rows = ReadRows();
        Assert.That(rows.Count, Is.GreaterThan(0), "traceability CSV must not be empty");

        foreach (var row in rows)
        {
            Assert.That(row, Has.Length.EqualTo(5), $"row '{row[0]}' must have exactly 5 fields, found {row.Length}");
            Assert.That(row.Any(field => field.Contains('\n', StringComparison.Ordinal)), Is.False,
                $"row '{row[0]}' must stay on a single physical line");
        }

        var ids = rows.Select(r => r[0]).ToList();
        var duplicates = ids.GroupBy(id => id, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();
        Assert.That(duplicates, Is.Empty, "duplicate requirement ids: " + string.Join(", ", duplicates));

        var badStatuses = rows
            .Where(r => !AllowedStatuses.Contains(r[3], StringComparer.Ordinal))
            .Select(r => $"{r[0]}={r[3]}")
            .ToList();
        Assert.That(badStatuses, Is.Empty, "unexpected statuses: " + string.Join(", ", badStatuses));
    }

    [Test]
    public void MascotAcceptanceRows_ArePresent_AndNotClaimedDone()
    {
        var rows = ReadRows();
        for (var i = 1; i <= 8; i++)
        {
            var id = $"AT-MAS-{i:D2}";
            var row = rows.SingleOrDefault(r => r[0] == id);
            Assert.That(row, Is.Not.Null, $"{id} must be present in the traceability table");
            Assert.That(row![3], Is.EqualTo("Not started"), $"{id} has no implementation, so it cannot be Done");
        }
    }

    [Test]
    public void CitedTestFixtures_ExistUnderTestsFolder()
    {
        var testsRoot = Path.Combine(FindRepoRoot(), "tests");
        var fixtureNames = Directory
            .EnumerateFiles(testsRoot, "*.cs", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => name is not null)
            .ToHashSet(StringComparer.Ordinal);

        var citation = new Regex(@"\b[A-Z][A-Za-z0-9]*Tests\b", RegexOptions.CultureInvariant);
        var missing = new List<string>();

        foreach (var row in ReadRows())
        {
            foreach (Match match in citation.Matches(row[4]))
            {
                if (!fixtureNames.Contains(match.Value))
                {
                    missing.Add($"{row[0]} cites {match.Value}");
                }
            }
        }

        Assert.That(missing, Is.Empty, "citations with no matching fixture: " + string.Join("; ", missing));
    }

    private static List<string[]> ReadRows()
    {
        var path = Path.Combine(FindRepoRoot(), "docs", "progress", "p1-traceability.csv");
        Assert.That(File.Exists(path), Is.True, $"{path} must exist");

        var lines = File.ReadAllLines(path, Encoding.UTF8)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();

        Assert.That(lines.Count, Is.GreaterThan(1), "CSV must have a header and at least one requirement row");
        Assert.That(lines[0], Is.EqualTo("id,priority,short text,status,evidence"), "CSV header changed");

        return lines.Skip(1).Select(SplitCsvLine).ToList();
    }

    private static string[] SplitCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(ch);
                }
            }
            else if (ch == '"')
            {
                inQuotes = true;
            }
            else if (ch == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        Assert.That(inQuotes, Is.False, "unterminated quoted field in traceability CSV");
        fields.Add(current.ToString());
        return fields.ToArray();
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "AppBrief.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        Assert.Fail($"repository root (AppBrief.slnx) not found above {AppContext.BaseDirectory}");
        return AppContext.BaseDirectory;
    }
}
