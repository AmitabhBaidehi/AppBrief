namespace AppBrief.Contracts.Ai;

public sealed record InputAsset(
    string AssetId,
    string ProjectId,
    string FileName,
    string RelativePath,
    string Extension,
    string ContentHash,
    string Version,
    string? SupersedesAssetId,
    string AssetKind,
    string ParseStatus,
    DateTimeOffset RegisteredAt,
    bool IsReadOnly,
    string? MediaType = null,
    string? ParserName = null,
    string? ParserVersion = null);

public sealed record EvidenceBundle(
    string BundleId,
    string ProjectId,
    string TaskType,
    IReadOnlyList<EvidenceFact> Facts,
    IReadOnlyList<EvidenceClaim> Claims,
    IReadOnlyList<string> AllowedFactIds,
    IReadOnlyList<string> AllowedClaimIds,
    int MaxInputTokens,
    string PromptTemplateVersion,
    DateTimeOffset CreatedAt);

public sealed record EvidenceFact(
    string FactId,
    string FactType,
    string Name,
    string Summary,
    IReadOnlyList<EvidenceSourceReference> SourceRefs);

public sealed record EvidenceSourceReference(string AssetId, EvidenceSourceLocation Location);

public sealed record EvidenceSourceLocation(
    string? FilePath = null,
    int? Page = null,
    string? Sheet = null,
    int? Slide = null,
    string? Heading = null,
    int? ParagraphIndex = null,
    int? TableIndex = null,
    int? RowIndex = null,
    int? ColumnIndex = null,
    int? StartOffset = null,
    int? EndOffset = null);

public sealed record EvidenceClaim(
    string ClaimId,
    string Text,
    string Status,
    string SourceAssetId);
