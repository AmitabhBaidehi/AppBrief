using System.Globalization;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Security;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Stages;

/// <summary>
/// Builds the table-mode sections of a planned document directly from fact records.
/// The output is fully determined by the Fact Store, so every row is traceable to a FactId
/// and no model call is made.
/// </summary>
public static class DeterministicSectionRenderer
{
    /// <summary>Maximum number of fact rows written per section.</summary>
    public const int MaxRows = 200;

    private static readonly IReadOnlyList<string> DefaultColumns = Array.AsReadOnly(new[] { "Entity", "Kind", "Identifier", "Source" });
    private static readonly IReadOnlyList<string> TraceabilityHeaders = Array.AsReadOnly(new[] { "Fact ID", "Entity type", "Source location" });

    /// <summary>Builds one table section for the supplied plan and its selected facts.</summary>
    /// <param name="plan">Section plan whose columns and title are used.</param>
    /// <param name="facts">Facts selected for the section.</param>
    /// <returns>A section whose only elements are a table, a truncation note and a traceability table.</returns>
    public static DocumentSection Build(SectionPlan plan, IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(facts);

        var ordered = facts
            .OrderBy(fact => fact.Type)
            .ThenBy(fact => fact.Name, StringComparer.Ordinal)
            .ThenBy(fact => fact.Id.Value, StringComparer.Ordinal)
            .ToArray();
        var elements = new List<DocumentElement>();
        if (ordered.Length == 0)
        {
            elements.Add(new ClassifiedParagraphElement("Not found in analysed inputs.", "Unknown"));
        }
        else
        {
            var rows = ordered.Take(MaxRows)
                .Select(fact => new TableRow(new[]
                {
                    new TableCell(SecretMasker.Mask(fact.Name)),
                    new TableCell(fact.Type.ToString()),
                    new TableCell(SecretMasker.Mask(fact.NaturalKey)),
                    new TableCell(DescribeLocation(fact))
                }))
                .ToArray();
            elements.Add(new TableElement(
                plan.TableColumns ?? DefaultColumns,
                rows,
                plan.Title,
                DocumentElementConfidence.Confirmed));
            if (ordered.Length > MaxRows)
            {
                elements.Add(new ParagraphElement(
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "Table shows the first {0} of {1} matching facts; the remainder stay in the fact store.",
                        MaxRows,
                        ordered.Length),
                    DocumentElementConfidence.Confirmed));
            }
        }

        elements.Add(new HeadingElement("Traceability", 2));
        elements.Add(new TableElement(
            TraceabilityHeaders,
            ordered.Take(MaxRows)
                .Select(fact => new TableRow(new[]
                {
                    new TableCell(fact.Id.Value),
                    new TableCell(fact.Type.ToString()),
                    new TableCell(DescribeLocation(fact))
                }))
                .ToArray(),
            "Section traceability",
            DocumentElementConfidence.Confirmed));

        return new DocumentSection(plan.Title, elements, ordered.Select(fact => fact.Id.Value).ToArray());
    }

    private static string DescribeLocation(Fact fact)
    {
        if (!string.IsNullOrWhiteSpace(fact.Location.FilePath))
        {
            return fact.Location.LineNumber is int line and > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1}", fact.Location.FilePath, line)
                : fact.Location.FilePath;
        }

        return fact.Location.DatabaseObject ?? fact.Location.DocumentLocation ?? "Not recorded";
    }
}
