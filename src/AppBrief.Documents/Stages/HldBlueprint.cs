using System.Globalization;
using System.Text;
using System.Text.Json;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Stages;

/// <summary>
/// Blueprint definition for a single deterministic HLD (D04) section.
/// </summary>
public sealed record HldSectionBlueprint(
    string Id,
    string Title,
    Func<HldBuildContext, ValueTask<DocumentSection>> Builder,
    int MaxBodyRows = HldBuildContext.DefaultMaxBodyRows);

/// <summary>
/// Shared state and helpers passed to each HLD (D04) section builder.
/// </summary>
public sealed class HldBuildContext
{
    public const int DefaultMaxBodyRows = 25;
    private static readonly JsonSerializerOptions JsonIndented = new() { WriteIndented = true };

    public HldBuildContext(
        string projectName,
        string? sourceRoot,
        IReadOnlyList<Fact> rawFacts,
        IReadOnlyList<Fact> filteredFacts,
        IReadOnlyDictionary<string, int> callSiteCounts,
        IFactStore factStore,
        IDiagramArtifactService? diagramArtifacts)
    {
        ProjectName = projectName;
        SourceRoot = sourceRoot;
        RawFacts = rawFacts;
        Facts = filteredFacts;
        CallSiteCounts = callSiteCounts;
        FactStore = factStore;
        DiagramArtifacts = diagramArtifacts;
    }

    public string ProjectName { get; }
    public string? SourceRoot { get; }
    public IReadOnlyList<Fact> RawFacts { get; }
    public IReadOnlyList<Fact> Facts { get; }
    public IReadOnlyDictionary<string, int> CallSiteCounts { get; }
    public IFactStore FactStore { get; }
    public IDiagramArtifactService? DiagramArtifacts { get; }

    public List<(string SectionTitle, TableElement FullTable)> AppendixOverflowTables { get; } = new();
    public List<(string Item, string Kind, string Location)> SourceReferences { get; } = new();

    public void TrackSource(Fact fact)
    {
        var loc = DocumentPageBudgets.FormatRelativeLocation(fact);
        if (!string.IsNullOrWhiteSpace(loc) && loc != "Not recorded")
        {
            SourceReferences.Add((fact.Name, fact.Type.ToString(), loc));
        }
    }

    public TableElement BuildCappedTable(
        string sectionTitle,
        IReadOnlyList<string> headers,
        IReadOnlyList<TableRow> allRows,
        string? caption = null,
        int maxBodyRows = DefaultMaxBodyRows,
        DocumentElementConfidence confidence = DocumentElementConfidence.Confirmed)
    {
        var colCount = Math.Min(headers.Count, DocumentPageBudgets.MaxMarkdownTableColumns);
        var cappedHeaders = headers.Take(colCount).ToArray();
        var normalizedRows = allRows.Select(r => new TableRow(
            Enumerable.Range(0, colCount)
                .Select(i => new TableCell(DocumentPageBudgets.TruncateCell(i < r.Cells.Count ? r.Cells[i].Text : string.Empty)))
                .ToArray())).ToArray();

        if (normalizedRows.Length > maxBodyRows)
        {
            var overflowRows = normalizedRows.Skip(maxBodyRows).ToArray();
            AppendixOverflowTables.Add((sectionTitle, new TableElement(
                cappedHeaders,
                overflowRows,
                $"{caption ?? sectionTitle} (continued, rows {maxBodyRows + 1}-{normalizedRows.Length})",
                confidence)));
        }

        return new TableElement(
            cappedHeaders,
            normalizedRows.Take(maxBodyRows).ToArray(),
            caption,
            confidence);
    }

    /// <summary>Exports any overflow tables to CSV and JSON files beside the document outputs.</summary>
    public async Task ExportOverflowFilesAsync(string outputDirectory, string baseFileName, CancellationToken ct)
    {
        if (AppendixOverflowTables.Count == 0) return;

        var csvPath = Path.Combine(outputDirectory, baseFileName + "-overflow.csv");
        var jsonPath = Path.Combine(outputDirectory, baseFileName + "-overflow.json");

        var sb = new StringBuilder();
        sb.AppendLine("Section,Col1,Col2,Col3,Col4");
        var jsonEntries = new List<object>();

        foreach (var (sectionTitle, table) in AppendixOverflowTables)
        {
            foreach (var row in table.Rows)
            {
                var c0 = row.Cells.Count > 0 ? row.Cells[0].Text : string.Empty;
                var c1 = row.Cells.Count > 1 ? row.Cells[1].Text : string.Empty;
                var c2 = row.Cells.Count > 2 ? row.Cells[2].Text : string.Empty;
                var c3 = row.Cells.Count > 3 ? row.Cells[3].Text : string.Empty;
                sb.AppendLine(CultureInfo.InvariantCulture,
                    $"{CsvEscape(sectionTitle)},{CsvEscape(c0)},{CsvEscape(c1)},{CsvEscape(c2)},{CsvEscape(c3)}");
                jsonEntries.Add(new { section = sectionTitle, headers = table.Headers, cells = row.Cells.Select(c => c.Text).ToArray() });
            }
        }

        await File.WriteAllTextAsync(csvPath, sb.ToString(), new UTF8Encoding(false), ct).ConfigureAwait(false);
        await File.WriteAllTextAsync(jsonPath, JsonSerializer.Serialize(jsonEntries, JsonIndented), new UTF8Encoding(false), ct).ConfigureAwait(false);
    }

    private static string CsvEscape(string s) =>
        "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
