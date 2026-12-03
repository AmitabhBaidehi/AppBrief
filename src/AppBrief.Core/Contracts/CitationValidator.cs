using System.Text.RegularExpressions;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Serialization;

namespace AppBrief.Core.Contracts;

/// <summary>Validates citation membership before checking identifier anchors against cited facts.</summary>
public sealed class CitationValidator : ICitationValidator
{
    private static readonly Regex[] AnchorPatterns =
    {
        new("[\\\"'`\\[](?<anchor>[^\\\"'`\\]]+)[\\\"'`\\]]", RegexOptions.CultureInvariant | RegexOptions.Compiled),
        new("(?<anchor>[A-Za-z_][A-Za-z0-9_]*(?:\\.[A-Za-z_][A-Za-z0-9_]*)+)", RegexOptions.CultureInvariant | RegexOptions.Compiled),
        new("(?i)(?<anchor>[A-Za-z_][A-Za-z0-9_./-]*)\\s+(?:database\\s+)?(?:table|column|stored\\s+procedure|procedure|route|class|method|role|page|control)\\b", RegexOptions.CultureInvariant | RegexOptions.Compiled),
        new("(?i)\\b(?:table|column|stored\\s+procedure|procedure|route|class|method|role|page|control)\\s+(?:named|called)\\s+(?<anchor>[A-Za-z_][A-Za-z0-9_./-]*)", RegexOptions.CultureInvariant | RegexOptions.Compiled)
    };

    private readonly ContractSchemaValidator _schemaValidator;

    public CitationValidator(ContractSchemaValidator schemaValidator)
    {
        _schemaValidator = schemaValidator ?? throw new ArgumentNullException(nameof(schemaValidator));
    }

    public CitationValidationResult Validate(
        AISectionOutput output,
        EvidenceBundle bundle,
        IReadOnlyDictionary<string, FactRecord> factStore,
        IReadOnlyDictionary<string, ClaimRecord> claimStore)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(bundle);
        ArgumentNullException.ThrowIfNull(factStore);
        ArgumentNullException.ThrowIfNull(claimStore);

        var schemaResult = _schemaValidator.Validate(ContractSchema.AISectionOutput, output);
        if (!schemaResult.IsValid)
        {
            var schemaIssue = new CitationIssue(
                string.Empty,
                CitationIssueCodes.SchemaInvalid,
                "AI section output does not satisfy its JSON schema.",
                null);
            return new CitationValidationResult(
                false,
                new[] { schemaIssue },
                output.Statements.Count,
                0,
                0,
                0);
        }

        var allowedFactIds = new HashSet<string>(bundle.AllowedFactIds, StringComparer.Ordinal);
        var allowedClaimIds = new HashSet<string>(bundle.AllowedClaimIds, StringComparer.Ordinal);
        var bundleFactIds = new HashSet<string>(bundle.Facts.Select(fact => fact.FactId), StringComparer.Ordinal);
        var bundleClaimIds = new HashSet<string>(bundle.Claims.Select(claim => claim.ClaimId), StringComparer.Ordinal);
        var issues = new List<CitationIssue>();
        var structurallyValidCount = 0;
        var anchorValidCount = 0;
        var acceptedCount = 0;

        for (var index = 0; index < output.Statements.Count; index++)
        {
            var statement = output.Statements[index];
            var issueCountBeforeStatement = issues.Count;
            var validFactIds = new List<string>();

            foreach (var factId in statement.FactIds)
            {
                if (!factStore.ContainsKey(factId))
                {
                    issues.Add(new CitationIssue(statement.StatementId, CitationIssueCodes.UnknownId, "FactId does not resolve in the Fact Store.", factId));
                    continue;
                }

                if (!allowedFactIds.Contains(factId) || !bundleFactIds.Contains(factId))
                {
                    issues.Add(new CitationIssue(statement.StatementId, CitationIssueCodes.OutOfBundle, "FactId is not included in this EvidenceBundle.", factId));
                    continue;
                }

                validFactIds.Add(factId);
            }

            var validClaimCount = 0;
            foreach (var claimId in statement.ClaimIds)
            {
                if (!claimStore.ContainsKey(claimId))
                {
                    issues.Add(new CitationIssue(statement.StatementId, CitationIssueCodes.UnknownId, "ClaimId does not resolve in the claim store.", null));
                    continue;
                }

                if (!allowedClaimIds.Contains(claimId) || !bundleClaimIds.Contains(claimId))
                {
                    issues.Add(new CitationIssue(statement.StatementId, CitationIssueCodes.OutOfBundle, "ClaimId is not included in this EvidenceBundle.", null));
                    continue;
                }

                validClaimCount++;
            }

            if (string.Equals(statement.Classification, "EvidenceBased", StringComparison.Ordinal) &&
                validFactIds.Count + validClaimCount == 0)
            {
                issues.Add(new CitationIssue(statement.StatementId, CitationIssueCodes.EmptyCitation, "EvidenceBased statements require at least one valid citation.", null));
            }

            var structurallyValid = issues.Count == issueCountBeforeStatement;
            if (structurallyValid)
            {
                structurallyValidCount++;
            }

            var anchors = ExtractAnchors(statement.Text);
            var hasValidBundleCitation = validFactIds.Count + validClaimCount > 0;
            var anchorMismatch = structurallyValid && anchors.Any(anchor =>
                !validFactIds.Any(factId => ContainsAnchor(factStore[factId].SearchText, anchor))
                && !(hasValidBundleCitation && bundle.Facts.Any(bundleFact =>
                    ContainsAnchor(bundleFact.Summary, anchor)
                    || (factStore.TryGetValue(bundleFact.FactId, out var bundleRecord)
                        && ContainsAnchor(bundleRecord.SearchText, anchor)))));

            if (anchorMismatch)
            {
                issues.Add(new CitationIssue(
                    statement.StatementId,
                    CitationIssueCodes.AnchorMismatch,
                    "A named identifier is not present in the SearchText of a cited fact.",
                    validFactIds.FirstOrDefault()));
            }
            else if (structurallyValid)
            {
                anchorValidCount++;
            }

            if (!structurallyValid || anchorMismatch)
            {
                output.Statements[index] = statement with
                {
                    Classification = "Unknown",
                    ReviewRequired = true
                };
            }
            else
            {
                acceptedCount++;
            }
        }

        return new CitationValidationResult(
            acceptedCount == output.Statements.Count,
            issues,
            output.Statements.Count,
            structurallyValidCount,
            anchorValidCount,
            acceptedCount);
    }

    /// <summary>Validates raw provider JSON before deserialization can discard unknown fields.</summary>
    public CitationValidationResult ValidateJson(
        string outputJson,
        EvidenceBundle bundle,
        IReadOnlyDictionary<string, FactRecord> factStore,
        IReadOnlyDictionary<string, ClaimRecord> claimStore) =>
        ValidateJson(outputJson, bundle, factStore, claimStore, out _);

    public CitationValidationResult ValidateJson(
        string outputJson,
        EvidenceBundle bundle,
        IReadOnlyDictionary<string, FactRecord> factStore,
        IReadOnlyDictionary<string, ClaimRecord> claimStore,
        out AISectionOutput? normalizedOutput)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputJson);
        ArgumentNullException.ThrowIfNull(bundle);
        ArgumentNullException.ThrowIfNull(factStore);
        ArgumentNullException.ThrowIfNull(claimStore);

        var schemaResult = _schemaValidator.ValidateJson(ContractSchema.AISectionOutput, outputJson);
        AISectionOutput? output = null;
        try
        {
            output = ContractJsonSerializer.Deserialize<AISectionOutput>(outputJson);
        }
        catch (System.Text.Json.JsonException)
        {
            // Invalid JSON has no safe statement structure to mutate or accept.
            output = null;
        }

        if (!schemaResult.IsValid)
        {
            var count = output?.Statements?.Count ?? 0;
            if (output?.Statements is not null)
            {
                for (var index = 0; index < output.Statements.Count; index++)
                {
                    output.Statements[index] = output.Statements[index] with
                    {
                        Classification = "Unknown",
                        ReviewRequired = true
                    };
                }
            }

            normalizedOutput = output;
            return new CitationValidationResult(
                false,
                new[] { new CitationIssue(string.Empty, CitationIssueCodes.SchemaInvalid, "AI section output does not satisfy its JSON schema.", null) },
                count,
                0,
                0,
                0);
        }

        if (output is null)
        {
            normalizedOutput = null;
            return new CitationValidationResult(false,
                new[] { new CitationIssue(string.Empty, CitationIssueCodes.SchemaInvalid, "AI section output could not be parsed.", null) },
                0, 0, 0, 0);
        }

        var result = Validate(output, bundle, factStore, claimStore);
        normalizedOutput = output;
        return result;
    }

    private static IReadOnlyList<string> ExtractAnchors(string text)
    {
        var anchors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pattern in AnchorPatterns)
        {
            foreach (Match match in pattern.Matches(text))
            {
                var anchor = match.Groups["anchor"].Value.Trim().Trim('[', ']', '\"', '\'', '`');
                if (anchor.Length > 0)
                {
                    anchors.Add(anchor);
                }
            }
        }

        return anchors.OrderBy(anchor => anchor, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static bool ContainsAnchor(string searchText, string anchor)
    {
        var pattern = $@"(?<![\p{{L}}\p{{Nd}}_]){Regex.Escape(anchor)}(?![\p{{L}}\p{{Nd}}_])";
        return Regex.IsMatch(searchText, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
