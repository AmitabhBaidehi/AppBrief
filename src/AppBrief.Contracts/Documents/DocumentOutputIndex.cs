namespace AppBrief.Contracts.Documents;

/// <summary>
/// One document written by a run, as recorded in the outputs folder (FR-PRG-05, FR-UI-02).
/// </summary>
/// <param name="DocumentNumber">Catalog number.</param>
/// <param name="Title">Document title.</param>
/// <param name="Files">Files written for the document, in format order.</param>
/// <param name="CreatedAtUtc">When the document was written.</param>
public sealed record DocumentOutputIndexEntry(
    int DocumentNumber,
    string Title,
    IReadOnlyList<string> Files,
    DateTimeOffset CreatedAtUtc,
    string Status = "Generated",
    string? SkipReason = null);

/// <summary>
/// Index of the documents present in an outputs revision folder, so a reopened project can list them without
/// running the analysis again.
/// </summary>
public static class DocumentOutputIndex
{
    /// <summary>Name of the index file inside a revision folder.</summary>
    public const string FileName = "documents.index.json";
}
