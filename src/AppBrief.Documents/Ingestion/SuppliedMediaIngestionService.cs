using System.Text;
using System.Text.RegularExpressions;
using AppBrief.Core.Security;

namespace AppBrief.Documents.Ingestion;

/// <summary>Extracts raw text from images or scanned PDFs (FR-DOC-05, FR-DOC-08).</summary>
public interface IOcrEngine
{
    Task<string> RecognizeTextAsync(string filePath, CancellationToken cancellationToken = default);
}

/// <summary>Extracts candidate nodes/edges from images via a vision-capable model (FR-DOC-08).</summary>
public interface IVisionDiagramExtractor
{
    Task<IReadOnlyList<VisionProposedElement>> ExtractElementsAsync(
        string imagePath,
        string? ocrText,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default heuristic/fallback OCR + Vision ingestion pipeline that feeds <see cref="SuppliedMediaReviewGate"/>.
/// Nothing enters requirements until confirmed by the user (FR-DOC-08).
/// </summary>
public sealed partial class SuppliedMediaIngestionService
{
    private static readonly char[] LineBreakChars = { '\r', '\n' };
    private readonly IOcrEngine? _ocrEngine;
    private readonly IVisionDiagramExtractor? _visionExtractor;

    public SuppliedMediaIngestionService(IOcrEngine? ocrEngine = null, IVisionDiagramExtractor? visionExtractor = null)
    {
        _ocrEngine = ocrEngine;
        _visionExtractor = visionExtractor;
    }

    public async Task<SuppliedMediaReviewGate> IngestAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        cancellationToken.ThrowIfCancellationRequested();

        var ocrText = _ocrEngine is not null
            ? await _ocrEngine.RecognizeTextAsync(filePath, cancellationToken).ConfigureAwait(false)
            : string.Empty;

        var proposals = new List<VisionProposedElement>();
        if (_visionExtractor is not null)
        {
            var extracted = await _visionExtractor.ExtractElementsAsync(filePath, ocrText, cancellationToken).ConfigureAwait(false);
            proposals.AddRange(extracted.Select(p => p with { IsConfirmedByUser = false }));
        }

        if (proposals.Count == 0 && !string.IsNullOrWhiteSpace(ocrText))
        {
            var index = 1;
            foreach (var line in ocrText.Split(LineBreakChars, StringSplitOptions.RemoveEmptyEntries))
            {
                var clean = SecretMasker.Mask(WhitespaceRegex().Replace(line.Trim(), " "));
                if (clean.Length < 3) continue;
                var kind = clean.Contains("->", StringComparison.Ordinal) || clean.Contains("=>", StringComparison.Ordinal)
                    ? "Edge"
                    : clean.EndsWith('?') ? "Decision" : "Node";
                proposals.Add(new VisionProposedElement($"OCR-{index++:000}", kind, clean, IsConfirmedByUser: false));
                if (index > 100) break;
            }
        }

        return new SuppliedMediaReviewGate(Path.GetFileName(filePath), proposals);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
