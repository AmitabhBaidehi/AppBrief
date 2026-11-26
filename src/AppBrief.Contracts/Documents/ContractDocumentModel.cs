namespace AppBrief.Contracts.Documents;

/// <summary>
/// Contract-shaped document DTO. Existing writer-facing DocumentModel remains authoritative in its layer;
/// DocumentModelContractAdapter maps it to this wire format.
/// </summary>
public sealed record DocumentModelContract(
    string DocumentId,
    string ProjectId,
    string DocumentType,
    string Title,
    string Version,
    string ReviewState,
    IReadOnlyList<ContractDocumentSection> Sections);

public sealed record ContractDocumentSection(
    string SectionId,
    string Title,
    IReadOnlyList<ContractDocumentBlock> Blocks);

public sealed record ContractDocumentBlock(
    string BlockId,
    string BlockType,
    object Content,
    IReadOnlyList<string> FactIds,
    IReadOnlyList<string> ClaimIds,
    string Classification);
