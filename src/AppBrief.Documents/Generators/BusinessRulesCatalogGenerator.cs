using System.Globalization;
using System.Text.Json;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 7: Business Rules and Validation Catalog (SRS section 8, FR-COD-14).
/// </summary>
public sealed class BusinessRulesCatalogGenerator
{
    public const string DocumentTitle = "Business Rules and Validation Catalog";
    public const string DocumentId = "DOC-07";

    private static readonly string[] RuleHeaders = { "Kind", "Condition / Expression", "Outcome", "Location", "Confidence" };

    private readonly IFactStore _factStore;
    private readonly TimeProvider _timeProvider;

    public BusinessRulesCatalogGenerator(IFactStore factStore, TimeProvider? timeProvider = null)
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

        var ruleFacts = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Rule, cancellationToken).ConfigureAwait(false);
        var rows = new List<TableRow>();

        foreach (var fact in ruleFacts)
        {
            var (kind, expr, outcome) = ParseRule(fact);
            var loc = fact.Location.FilePath is not null
                ? $"{fact.Location.FilePath}:{fact.Location.LineNumber?.ToString(CultureInfo.InvariantCulture) ?? "-"}"
                : "-";
            rows.Add(GeneratorHelpers.Row(kind, expr, outcome, loc, fact.Confidence.ToString()));
        }

        if (rows.Count == 0)
        {
            rows.Add(GeneratorHelpers.Row("None", "No deterministic validation or guard rules extracted.", "-", "-", nameof(Confidence.NeedsReview)));
        }

        var sections = new List<DocumentSection>
        {
            new("1. Extracted Business Rules and Validations", new DocumentElement[]
            {
                new ParagraphElement(
                    $"Catalogs {ruleFacts.Count.ToString(CultureInfo.InvariantCulture)} validation attributes, FluentValidation rules, and guard conditions extracted from {projectName}.",
                    DocumentElementConfidence.Inferred),
                new TableElement(RuleHeaders, rows, "Business Rule Candidates", DocumentElementConfidence.Inferred)
            }, ruleFacts.Select(f => f.Id.Value).ToList()),
            GeneratorHelpers.BuildMethodAndLimitationsSection(
                2,
                "Rules are extracted via Roslyn syntax analysis from DataAnnotations, FluentValidation RuleFor calls, and guard if-statements.",
                "Complex business rationale and rules stored exclusively in external rule engines or database row data are labelled Inferred or omitted.")
        };

        var metadata = new DocumentMetadata(DocumentTitle, projectName, DocumentId, revision, _timeProvider.GetUtcNow());
        return new DocumentModel(metadata, sections);
    }

    private static (string Kind, string Expr, string Outcome) ParseRule(Fact fact)
    {
        if (!string.IsNullOrWhiteSpace(fact.DisplayDataJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(fact.DisplayDataJson);
                var root = doc.RootElement;
                var kind = root.TryGetProperty("Kind", out var k) ? k.GetString() ?? "Rule" : "Rule";
                var expr = root.TryGetProperty("ConditionExpression", out var e) ? e.GetString() ?? fact.Name : fact.Name;
                var outcome = root.TryGetProperty("Outcome", out var o) ? o.GetString() ?? "-" : "-";
                return (kind, expr, outcome);
            }
            catch (JsonException)
            {
            }
        }
        return ("Rule", fact.Name, "-");
    }
}
