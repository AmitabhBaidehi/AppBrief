namespace AppBrief.Contracts.Documents;

/// <summary>
/// One document written during a run (FR-PRG-05).
/// </summary>
/// <param name="DocumentNumber">Catalog number, 1 to 16.</param>
/// <param name="Title">Document title.</param>
/// <param name="Paths">Files written, in format order (DOCX then Markdown).</param>
/// <param name="ReadyAtUtc">When the document was finished.</param>
public sealed record DocumentArtifact(
    int DocumentNumber,
    string Title,
    IReadOnlyList<string> Paths,
    DateTimeOffset ReadyAtUtc);

/// <summary>
/// Receives each document the moment it is written, while the run continues (FR-PRG-05). Progress reporters that
/// also implement this interface publish artifacts live; the document stage only needs the interface, so it does
/// not depend on the UI.
/// </summary>
public interface IDocumentArtifactSink
{
    /// <summary>
    /// Publishes a finished document.
    /// </summary>
    /// <param name="artifact">The document and its files.</param>
    void Publish(DocumentArtifact artifact);
}
