using System.Globalization;
using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 15: Gaps, Risks and Open Questions (SRS section 8 catalog row, FR-COD-18,
/// FR-COV-01, FR-COV-02, FR-COV-03, FR-GEN-03, FR-GEN-04, FR-GEN-10, FR-QG-04, FR-QG-10, FR-EXP-03, FR-EXP-05).
/// Deterministically constructs the document model from the Coverage Ledger and Fact Store:
/// unresolved references, missing vendor assemblies, unsupported reflection patterns, skipped items,
/// low-confidence observations, and structured questions for subject-matter experts.
/// </summary>
public sealed class GapsAndRisksGenerator
{
    public const string DocumentTitle = "Gaps, Risks and Open Questions";
    public const string DocumentId = "DOC-15";

    private static readonly string[] SummaryHeaders = { "Coverage Metric", "Count", "Coverage Status" };
    private static readonly string[] UnresolvedHeaders = { "Item Identifier", "Classification", "Reason / Missing Assembly", "Status" };
    private static readonly string[] UnsupportedHeaders = { "Pattern / Code Location", "Pattern Type", "Technical Limitation", "Impact" };
    private static readonly string[] SkippedHeaders = { "Excluded Path / Item", "Classification", "Exclusion Rule / Reason" };
    private static readonly string[] SmeQuestionsHeaders = { "Topic Area", "Open Question for Subject Matter Experts", "Context / Evidence" };
    private static readonly string[] UndeterminedHeaders = { "Category", "Reason Not Determined" };

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger _coverageLedger;
    private readonly TimeProvider _timeProvider;

    public GapsAndRisksGenerator(
        IFactStore factStore,
        ICoverageLedger coverageLedger,
        TimeProvider? timeProvider = null)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger ?? throw new ArgumentNullException(nameof(coverageLedger));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<DocumentModel> BuildDocumentAsync(
        string projectName,
        string revision = "1.0",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);

        var now = _timeProvider.GetUtcNow();

        // 1. Fetch coverage ledger entries and summary
        var coverageEntries = new List<CoverageEntry>();
        await foreach (var entry in _coverageLedger.GetAllEntriesAsync(cancellationToken).ConfigureAwait(false))
        {
            coverageEntries.Add(entry);
        }

        var coverageSummary = await _coverageLedger.GetSummaryAsync(cancellationToken).ConfigureAwait(false);

        // 2. Fetch unresolved reference facts from FactStore
        var unresolvedFacts = await LoadAsync(EntityType.UnresolvedReference, cancellationToken).ConfigureAwait(false);

        // 3. Partition entries
        var unresolvedEntries = coverageEntries
            .Where(e => e.Status == CoverageItemStatus.Unresolved || e.Status == CoverageItemStatus.Failed)
            .OrderBy(e => e.ItemIdentifier, StringComparer.Ordinal)
            .ToList();

        var unsupportedEntries = coverageEntries
            .Where(e => e.Status == CoverageItemStatus.Unsupported)
            .OrderBy(e => e.ItemIdentifier, StringComparer.Ordinal)
            .ToList();

        var skippedEntries = coverageEntries
            .Where(e => e.Status == CoverageItemStatus.Skipped)
            .OrderBy(e => e.ItemIdentifier, StringComparer.Ordinal)
            .ToList();

        var metadata = new DocumentMetadata(
            Title: DocumentTitle,
            ProjectName: projectName,
            DocumentId: DocumentId,
            Revision: revision,
            CreatedAtUtc: now);

        var sections = new List<DocumentSection>();
        var sectionNumber = 1;

        // Section 1: Executive Ledger and Coverage Summary
        sections.Add(BuildCoverageSummarySection(sectionNumber++, projectName, coverageSummary, unresolvedFacts));

        // Section 2: Unresolved References and Missing Assemblies
        sections.Add(BuildUnresolvedReferencesSection(sectionNumber++, unresolvedEntries, unresolvedFacts));

        // Section 3: Unsupported Reflection and Dynamic Patterns
        sections.Add(BuildUnsupportedPatternsSection(sectionNumber++, unsupportedEntries));

        // Section 4: Excluded Directories and Skipped Items
        sections.Add(BuildSkippedItemsSection(sectionNumber++, skippedEntries));

        // Section 5: Structured Questions for Subject Matter Experts (SMEs)
        sections.Add(BuildSmeQuestionsSection(sectionNumber++, unresolvedEntries, unsupportedEntries));

        // Section 6: Method and Limitations
        sections.Add(BuildMethodAndLimitationsSection(sectionNumber++, coverageSummary));

        return new DocumentModel(metadata, sections);
    }

    private static DocumentSection BuildCoverageSummarySection(
        int number,
        string projectName,
        CoverageSummary summary,
        IReadOnlyList<Fact> unresolvedFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                $"This document serves as the single source of truth for technical gaps, unresolved references, architectural limitations, "
                + $"and open questions discovered during the automated analysis of {projectName}. Per the Truth in Documentation standard (FR-COV-03), "
                + "AppBrief never claims completeness when any code or database construct remains unanalyzed or ambiguous.",
                DocumentElementConfidence.Confirmed),
            new ParagraphElement(
                $"Coverage Assessment: {summary.SummaryText} Total scanned units: {summary.TotalItems.ToString(CultureInfo.InvariantCulture)}, "
                + $"Analyzed: {summary.AnalyzedCount.ToString(CultureInfo.InvariantCulture)}, Unresolved: {summary.UnresolvedCount.ToString(CultureInfo.InvariantCulture)}, "
                + $"Unsupported: {summary.UnsupportedCount.ToString(CultureInfo.InvariantCulture)}, Skipped: {summary.SkippedCount.ToString(CultureInfo.InvariantCulture)}, "
                + $"Failed: {summary.FailedCount.ToString(CultureInfo.InvariantCulture)}.",
                DocumentElementConfidence.Confirmed)
        };

        var completenessLabel = summary.IsComplete ? "Complete (100% Deterministic)" : "Partial (Gaps / Limitations Present)";
        var rows = new List<TableRow>
        {
            Row("Total Scanned Items", summary.TotalItems.ToString(CultureInfo.InvariantCulture), "All files, projects, and database objects"),
            Row("Successfully Analyzed", summary.AnalyzedCount.ToString(CultureInfo.InvariantCulture), "Fully parsed into syntax / catalog facts"),
            Row("Unresolved Items", summary.UnresolvedCount.ToString(CultureInfo.InvariantCulture), "Missing assemblies or unresolvable symbols"),
            Row("Unsupported Patterns", summary.UnsupportedCount.ToString(CultureInfo.InvariantCulture), "Dynamic dispatch or reflection patterns"),
            Row("Skipped / Excluded", summary.SkippedCount.ToString(CultureInfo.InvariantCulture), "Default exclusions (bin/obj/node_modules)"),
            Row("Parsing Failures", summary.FailedCount.ToString(CultureInfo.InvariantCulture), "Syntax errors or corrupted file streams"),
            Row("Ledger Completeness", completenessLabel, summary.IsComplete ? "Verified" : "Action Required")
        };

        content.Add(new TableElement(SummaryHeaders, rows, "Analysis Coverage Ledger Metrics", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Executive Ledger and Coverage Summary",
            content,
            unresolvedFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildUnresolvedReferencesSection(
        int number,
        IReadOnlyList<CoverageEntry> unresolvedEntries,
        IReadOnlyList<Fact> unresolvedFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "The following items could not be resolved completely. Common root causes include missing third-party SDK assemblies, "
                + "unresolved external dependencies, or syntax errors preventing semantic binding.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var entry in unresolvedEntries)
        {
            rows.Add(Row(
                entry.ItemIdentifier,
                entry.ItemType,
                entry.Reason ?? "Missing assembly or symbol declaration",
                entry.Status.ToString()));
        }

        foreach (var fact in unresolvedFacts)
        {
            rows.Add(Row(
                fact.Name,
                "UnresolvedSymbol",
                fact.DisplayDataJson ?? "Symbol referenced but not declared in source",
                "Unresolved"));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "All references resolved", "No missing assemblies detected", "Analyzed"));
        }

        content.Add(new TableElement(UnresolvedHeaders, rows, "Unresolved References and Missing Dependencies", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Unresolved References and Missing Dependencies",
            content,
            unresolvedFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildUnsupportedPatternsSection(
        int number,
        IReadOnlyList<CoverageEntry> unsupportedEntries)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Static analysis cannot fully trace dynamic language constructs such as reflection (Activator.CreateInstance, Type.GetType), "
                + "late binding (dynamic), or runtime string-based SQL execution. These locations represent potential drift risks.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var entry in unsupportedEntries)
        {
            rows.Add(Row(
                entry.ItemIdentifier,
                entry.ItemType,
                entry.Reason ?? "Dynamic or reflection invocation",
                "Requires runtime inspection"));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "Static Code", "No reflection or dynamic patterns detected", "Low Risk"));
        }

        content.Add(new TableElement(UnsupportedHeaders, rows, "Unsupported and Dynamic Reflection Patterns", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Unsupported and Dynamic Code Patterns",
            content,
            Array.Empty<string>());
    }

    private static DocumentSection BuildSkippedItemsSection(
        int number,
        IReadOnlyList<CoverageEntry> skippedEntries)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Files and folders matching standard exclusion rules (e.g. build output bin/obj, package caches, minified vendor bundles) "
                + "are excluded from semantic analysis to prevent duplicate or irrelevant facts.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var entry in skippedEntries)
        {
            rows.Add(Row(
                entry.ItemIdentifier,
                entry.ItemType,
                entry.Reason ?? "Excluded by project options"));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "All files scanned", "No items excluded"));
        }

        content.Add(new TableElement(SkippedHeaders, rows, "Excluded Items and Skip Rules", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Excluded Directories and Skipped Items",
            content,
            Array.Empty<string>());
    }

    private static DocumentSection BuildSmeQuestionsSection(
        int number,
        IReadOnlyList<CoverageEntry> unresolved,
        IReadOnlyList<CoverageEntry> unsupported)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Based on the gaps and dynamic patterns identified above, the following structured questions should be reviewed with the application architects or development team:",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        if (unresolved.Count > 0)
        {
            rows.Add(Row(
                "External Dependencies",
                $"Are binaries or package feeds available for {unresolved.Count.ToString(CultureInfo.InvariantCulture)} unresolved external references?",
                $"Affects {unresolved[0].ItemIdentifier} and related modules"));
        }

        if (unsupported.Count > 0)
        {
            rows.Add(Row(
                "Dynamic Reflection",
                "What concrete runtime implementations are loaded by reflection in the identified factory methods?",
                $"Affects {unsupported[0].ItemIdentifier}"));
        }

        rows.Add(Row(
            "Database Migration",
            "Are there dynamic SQL execution paths or linked servers not covered in standard stored procedure definitions?",
            "Cross-database dependency validation"));

        content.Add(new TableElement(SmeQuestionsHeaders, rows, "Targeted Questions for Subject Matter Experts", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Targeted Questions for SMEs",
            content,
            Array.Empty<string>());
    }

    private static DocumentSection BuildMethodAndLimitationsSection(
        int number,
        CoverageSummary summary)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "This document is deterministically aggregated from the persistent SQLite Coverage Ledger and Fact Store. "
                + "Every gap cited maps to an exact file location, compiler symbol, or configuration key.",
                DocumentElementConfidence.Confirmed),
            new ParagraphElement(
                $"Summary audit status: {summary.SummaryText}",
                DocumentElementConfidence.Confirmed)
        };

        var notDeterminedRows = new List<TableRow>();
        if (!summary.IsComplete)
        {
            notDeterminedRows.Add(Row("Complete Semantic Resolution", $"{summary.UnresolvedCount.ToString(CultureInfo.InvariantCulture)} items lack external assembly metadata."));
        }

        if (notDeterminedRows.Count > 0)
        {
            content.Add(new TableElement(
                UndeterminedHeaders,
                notDeterminedRows,
                "Undetermined Categories",
                DocumentElementConfidence.Confirmed));
        }

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Method and Limitations",
            content,
            Array.Empty<string>());
    }

    private static TableRow Row(params string[] values)
    {
        return new TableRow(values.Select(v => new TableCell(v)).ToList());
    }

    private async Task<IReadOnlyList<Fact>> LoadAsync(EntityType type, CancellationToken cancellationToken)
    {
        var results = new List<Fact>();
        await foreach (var fact in _factStore.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
        {
            results.Add(fact);
        }
        return results;
    }
}
