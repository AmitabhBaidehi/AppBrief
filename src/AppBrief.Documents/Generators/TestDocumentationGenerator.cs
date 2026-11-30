using System.Globalization;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 13: Test Documentation (SRS section 8, FR-RTM-06).
/// Derives positive and negative test cases from extracted entry-point features and business rules,
/// alongside any supplied test-case facts.
/// </summary>
public sealed class TestDocumentationGenerator
{
    public const string DocumentTitle = "Test Documentation";
    public const string DocumentId = "DOC-13";

    private static readonly string[] TestCaseHeaders = { "Test ID", "Scenario", "Source", "Expected Result", "Confidence" };

    private readonly IFactStore _factStore;
    private readonly TimeProvider _timeProvider;

    public TestDocumentationGenerator(IFactStore factStore, TimeProvider? timeProvider = null)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<DocumentModel> BuildDocumentAsync(
        string projectName,
        string revision = "1.0",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);

        var features = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Feature, cancellationToken).ConfigureAwait(false);
        var rules = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Rule, cancellationToken).ConfigureAwait(false);
        var suppliedTests = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.TestCase, cancellationToken).ConfigureAwait(false);

        var rows = new List<TableRow>();
        int idx = 1;

        foreach (var tc in suppliedTests)
        {
            rows.Add(GeneratorHelpers.Row(
                $"TC-{idx++.ToString("D3", CultureInfo.InvariantCulture)}",
                tc.Name,
                tc.Location.FilePath ?? "Supplied",
                "Matches supplied test expectation",
                tc.Confidence.ToString()));
        }

        foreach (var f in features)
        {
            rows.Add(GeneratorHelpers.Row(
                $"TC-{idx++.ToString("D3", CultureInfo.InvariantCulture)}",
                $"Execute entry point {f.Name} with valid input",
                f.Location.FilePath ?? "-",
                "Completes without unhandled exception",
                nameof(Confidence.Inferred)));
        }

        foreach (var r in rules)
        {
            rows.Add(GeneratorHelpers.Row(
                $"TC-{idx++.ToString("D3", CultureInfo.InvariantCulture)}",
                $"Negative/boundary check for rule: {r.Name}",
                r.Location.FilePath ?? "-",
                "Validation or guard condition rejects invalid input",
                nameof(Confidence.Inferred)));
        }

        if (rows.Count == 0)
        {
            rows.Add(GeneratorHelpers.Row("TC-000", "No features or rules extracted for test derivation.", "-", "-", nameof(Confidence.NeedsReview)));
        }

        var sections = new List<DocumentSection>
        {
            new("1. Derived and Supplied Test Cases", new DocumentElement[]
            {
                new ParagraphElement(
                    $"Lists {rows.Count.ToString(CultureInfo.InvariantCulture)} test cases derived from {features.Count.ToString(CultureInfo.InvariantCulture)} features, {rules.Count.ToString(CultureInfo.InvariantCulture)} rules, and {suppliedTests.Count.ToString(CultureInfo.InvariantCulture)} supplied tests for {projectName}.",
                    DocumentElementConfidence.Inferred),
                new TableElement(TestCaseHeaders, rows, "Test Case Register", DocumentElementConfidence.Inferred)
            }, suppliedTests.Concat(features).Concat(rules).Select(f => f.Id.Value).ToList()),
            GeneratorHelpers.BuildMethodAndLimitationsSection(
                2,
                "Test cases are derived deterministically from entry points (happy path) and extracted validation/guard rules (negative/boundary cases).",
                "Derived test cases are labelled Inferred until verified against business intent by QA.")
        };

        var metadata = new DocumentMetadata(DocumentTitle, projectName, DocumentId, revision, _timeProvider.GetUtcNow());
        return new DocumentModel(metadata, sections);
    }
}
