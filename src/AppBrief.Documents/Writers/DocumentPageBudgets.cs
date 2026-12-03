using System.Globalization;
using System.Text;
using AppBrief.Contracts.Facts;

namespace AppBrief.Documents.Writers;

/// <summary>
/// Hard page budgets, table width limits, and cell formatting rules for generated deliverables.
/// </summary>
public static class DocumentPageBudgets
{
    public const int D04MaxPdfPages = 12;
    public const int D04MaxMarkdownBytes = 307_200; // 300 KB
    public const int D05MaxPdfPages = 18;
    public const int D05MaxMarkdownBytes = 307_200; // 300 KB
    public const double PortraitContentWidthInches = 6.45;
    public const double LandscapeContentWidthInches = 9.40;
    public const int DxaPerInch = 1440;
    public const int MaxTableCellChars = 120;
    public const int MaxMarkdownTableColumns = 4;
    public const int MaxMarkdownTableRowChars = 300;

    /// <summary>Truncates a table cell value to <paramref name="maxChars"/> characters with ellipsis.</summary>
    public static string TruncateCell(string? text, int maxChars = MaxTableCellChars)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var normalized = text
            .Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace('\n', ' ')
            .Replace('\r', ' ')
            .Trim();
        if (normalized.Length <= maxChars) return normalized;
        return maxChars <= 3 ? normalized[..maxChars] : normalized[..(maxChars - 3)].TrimEnd() + "...";
    }

    /// <summary>Formats a fact's source location as a project-relative path:line.</summary>
    public static string FormatRelativeLocation(Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        if (!string.IsNullOrWhiteSpace(fact.Location.FilePath))
        {
            var path = fact.Location.FilePath.Replace('\\', '/');
            var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var rel = parts.Length > 3 ? string.Join('/', parts[^3..]) : path;
            return fact.Location.LineNumber is int line and > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1}", rel, line)
                : rel;
        }
        return fact.Location.DatabaseObject ?? fact.Location.DocumentLocation ?? "Not recorded";
    }

    /// <summary>Computes proportional column widths (in arbitrary units) summing exactly to <paramref name="totalWidth"/>.</summary>
    public static int[] ComputeColumnWidths(
        IReadOnlyList<string> headers,
        IEnumerable<IReadOnlyList<string>> sampleRows,
        int totalWidth)
    {
        var count = headers.Count;
        if (count == 0) return Array.Empty<int>();
        if (count == 1) return new[] { totalWidth };

        var maxLens = new double[count];
        for (var i = 0; i < count; i++)
        {
            maxLens[i] = Math.Max(6, headers[i].Length);
        }

        foreach (var row in sampleRows.Take(30))
        {
            for (var i = 0; i < count && i < row.Count; i++)
            {
                maxLens[i] = Math.Max(maxLens[i], Math.Min(60, row[i].Length));
            }
        }

        var sum = maxLens.Sum();
        var minCol = Math.Max(1, Math.Min((int)Math.Floor(totalWidth * 0.12), totalWidth / (count * 2)));
        var widths = new int[count];
        var assigned = 0;
        for (var i = 0; i < count; i++)
        {
            var raw = (int)Math.Round(totalWidth * (maxLens[i] / sum));
            widths[i] = Math.Max(minCol, raw);
            assigned += widths[i];
        }

        // Adjust largest column so sum == totalWidth exactly
        var diff = totalWidth - assigned;
        if (diff != 0)
        {
            var maxIdx = 0;
            for (var i = 1; i < count; i++)
            {
                if (widths[i] > widths[maxIdx]) maxIdx = i;
            }
            widths[maxIdx] = Math.Max(minCol, widths[maxIdx] + diff);
        }

        return widths;
    }

    /// <summary>Inserts zero-width spaces after separators in long tokens so MigraDoc/PDF wraps identifiers cleanly.</summary>
    public static string InsertSoftWrapOpportunities(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length < 18) return text;
        var sb = new StringBuilder(text.Length + 8);
        var runLen = 0;
        foreach (var ch in text)
        {
            sb.Append(ch);
            if (char.IsWhiteSpace(ch))
            {
                runLen = 0;
            }
            else
            {
                runLen++;
                if (runLen >= 10 && (ch is '.' or '/' or '\\' or '_' or ':'))
                {
                    sb.Append('\u200B');
                    runLen = 0;
                }
            }
        }
        return sb.ToString();
    }
}
