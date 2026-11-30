using AppBrief.Contracts.Facts;

namespace AppBrief.Documents.Ingestion;

public sealed record VisionProposedElement(
    string ElementId,
    string Kind,
    string Label,
    bool IsConfirmedByUser = false);

/// <summary>
/// Holds OCR / vision-proposed nodes and edges from scanned PDFs (FR-DOC-05) or images (FR-DOC-08).
/// Nothing enters requirements until explicitly confirmed by the user, and all items carry Low/NeedsReview confidence.
/// </summary>
public sealed class SuppliedMediaReviewGate
{
    private readonly List<VisionProposedElement> _proposals = new();

    public string SourceFile { get; }
    public Confidence ConfidenceLevel => Confidence.NeedsReview;
    public IReadOnlyList<VisionProposedElement> Proposals => _proposals;

    public SuppliedMediaReviewGate(string sourceFile, IEnumerable<VisionProposedElement> proposals)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFile);
        ArgumentNullException.ThrowIfNull(proposals);
        SourceFile = sourceFile;
        _proposals.AddRange(proposals);
    }

    public void Confirm(string elementId)
    {
        var idx = _proposals.FindIndex(p => string.Equals(p.ElementId, elementId, StringComparison.Ordinal));
        if (idx >= 0)
        {
            _proposals[idx] = _proposals[idx] with { IsConfirmedByUser = true };
        }
    }

    public void Reject(string elementId) =>
        _proposals.RemoveAll(p => string.Equals(p.ElementId, elementId, StringComparison.Ordinal));

    public IReadOnlyList<VisionProposedElement> GetApprovedItems() =>
        _proposals.Where(p => p.IsConfirmedByUser).ToArray();
}
