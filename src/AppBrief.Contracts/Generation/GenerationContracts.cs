using AppBrief.Contracts.Ai;

namespace AppBrief.Contracts.Generation;

public sealed record ProviderCapabilities(
    bool SupportsStreaming,
    bool SupportsJsonMode,
    bool SupportsCancellation,
    int? MaxContextTokens,
    int? MaxOutputTokens,
    string ProviderName,
    string ModelTag);

public sealed record GenerationRequest(
    string ProjectId,
    string BundleId,
    string SectionId,
    string Prompt,
    int MaxOutputTokens,
    string? JsonSchemaName,
    string? ModelTag = null,
    double Temperature = 0.2);

public sealed record GenerationResult(
    bool Success,
    string? OutputJson,
    string? ErrorCode,
    string? ErrorMessage,
    int? InputTokens,
    int? OutputTokens,
    TimeSpan? Elapsed,
    string ProviderName,
    string ModelTag,
    string? FinishReason = null);

public sealed record CitationIssue(
    string StatementId,
    string Code,
    string Message,
    string? FactId);

public sealed record CitationValidationResult(
    bool IsValid,
    IReadOnlyList<CitationIssue> Issues,
    int CheckedStatementCount,
    int StructurallyValidStatementCount,
    int AnchorValidStatementCount,
    int AcceptedStatementCount);

public interface ITextGenerationProvider
{
    ProviderCapabilities GetCapabilities();

    Task<GenerationResult> GenerateAsync(
        GenerationRequest request,
        CancellationToken cancellationToken);
}

public interface ICitationValidator
{
    CitationValidationResult Validate(
        AISectionOutput output,
        EvidenceBundle bundle,
        IReadOnlyDictionary<string, FactRecord> factStore,
        IReadOnlyDictionary<string, ClaimRecord> claimStore);
}

/// <summary>Read-only search projection of a Fact Store record for citation checks.</summary>
public sealed record FactRecord(
    string FactId,
    string EntityType,
    string CanonicalName,
    string SearchText);

/// <summary>Read-only claim projection for structural citation checks.</summary>
public sealed record ClaimRecord(string ClaimId, string Text);

public static class CitationIssueCodes
{
    public const string UnknownId = "UNKNOWN_ID";
    public const string OutOfBundle = "OUT_OF_BUNDLE";
    public const string EmptyCitation = "EMPTY_CITATION";
    public const string AnchorMismatch = "ANCHOR_MISMATCH";
    public const string SchemaInvalid = "SCHEMA_INVALID";
}
