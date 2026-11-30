using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AppBrief.Contracts.Generation;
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

/// <summary>
/// Concrete OCR adapter using Windows built-in WinRT OCR via PowerShell when available on Windows 10/11 (FR-DOC-05, FR-DOC-08).
/// Falls back to empty text safely if no image file or OCR runtime is present.
/// </summary>
public sealed class WindowsOcrEngine : IOcrEngine
{
    public async Task<string> RecognizeTextAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!File.Exists(filePath)) return string.Empty;

        var ext = Path.GetExtension(filePath).ToUpperInvariant();
        if (ext is not (".PNG" or ".JPG" or ".JPEG" or ".BMP" or ".TIF" or ".TIFF"))
        {
            return string.Empty;
        }

        if (!OperatingSystem.IsWindows())
        {
            return string.Empty;
        }

        try
        {
            var safePath = filePath.Replace("'", "''", StringComparison.Ordinal);
            var script = "$ErrorActionPreference='SilentlyContinue';" +
                         "Add-Type -AssemblyName System.Runtime.WindowsRuntime;" +
                         "$null=[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime];" +
                         "$null=[Windows.Graphics.Imaging.BitmapDecoder,Windows.Graphics.Imaging,ContentType=WindowsRuntime];" +
                         "$null=[Windows.Media.Ocr.OcrEngine,Windows.Foundation,ContentType=WindowsRuntime];" +
                         "$asTaskGeneric=([System.WindowsRuntimeSystemExtensions].GetMethods()|Where-Object{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'})[0];" +
                         "Function WaitWinRt($t,$r){$m=$asTaskGeneric.MakeGenericMethod($r);$k=$m.Invoke($null,@($t));$k.Wait(-1)|Out-Null;$k.Result};" +
                         $"$f=WaitWinRt([Windows.Storage.StorageFile]::GetFileFromPathAsync('{safePath}'))([Windows.Storage.StorageFile]);" +
                         "if($f){$s=WaitWinRt($f.OpenAsync([Windows.Storage.FileAccessMode]::Read))([Windows.Storage.Streams.IRandomAccessStream]);" +
                         "$d=WaitWinRt([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($s))([Windows.Graphics.Imaging.BitmapDecoder]);" +
                         "$b=WaitWinRt($d.GetSoftwareBitmapAsync())([Windows.Graphics.Imaging.SoftwareBitmap]);" +
                         "$e=[Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages();" +
                         "if($e -and $b){$r=WaitWinRt($e.RecognizeAsync($b))([Windows.Media.Ocr.OcrResult]);if($r){Write-Output $r.Text}}}";

            var psi = new ProcessStartInfo("powershell", $"-NoProfile -NonInteractive -Command \"{script}\"")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc is null) return string.Empty;

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(10));
            var output = await proc.StandardOutput.ReadToEndAsync(cts.Token).ConfigureAwait(false);
            await proc.WaitForExitAsync(cts.Token).ConfigureAwait(false);
            return proc.ExitCode == 0 ? output.Trim() : string.Empty;
        }
        catch (Exception ex) when (ex is OperationCanceledException or InvalidOperationException or System.ComponentModel.Win32Exception or IOException)
        {
            return string.Empty;
        }
    }
}

/// <summary>
/// Concrete vision/diagram proposal extractor backed by <see cref="ITextGenerationProvider"/> when vision is supported,
/// or structured OCR heuristics when running offline without a vision provider (FR-DOC-08).
/// </summary>
public sealed class ProviderVisionDiagramExtractor : IVisionDiagramExtractor
{
    private readonly ITextGenerationProvider? _provider;

    public ProviderVisionDiagramExtractor(ITextGenerationProvider? provider = null)
    {
        _provider = provider;
    }

    public async Task<IReadOnlyList<VisionProposedElement>> ExtractElementsAsync(
        string imagePath,
        string? ocrText,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
        if (_provider is null || string.IsNullOrWhiteSpace(ocrText))
        {
            return Array.Empty<VisionProposedElement>();
        }

        var caps = _provider.GetCapabilities();
        if (!caps.SupportsJsonMode)
        {
            return Array.Empty<VisionProposedElement>();
        }

        var prompt = PromptSafetyFencing.FenceUntrustedData(
            "ocr_image_text",
            $"Extract flow nodes and edges as JSON array of {{id,kind,label}} from image '{Path.GetFileName(imagePath)}':\n{ocrText}");
        var result = await _provider.GenerateAsync(
            new GenerationRequest("vision", "media-review", Path.GetFileName(imagePath), prompt, 512, null),
            cancellationToken).ConfigureAwait(false);
        if (!result.Success || string.IsNullOrWhiteSpace(result.OutputJson))
        {
            return Array.Empty<VisionProposedElement>();
        }

        try
        {
            using var doc = JsonDocument.Parse(result.OutputJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<VisionProposedElement>();
            }
            var items = new List<VisionProposedElement>();
            foreach (var elem in doc.RootElement.EnumerateArray())
            {
                var id = elem.TryGetProperty("id", out var pId) ? pId.GetString() ?? $"VIS-{items.Count + 1:000}" : $"VIS-{items.Count + 1:000}";
                var kind = elem.TryGetProperty("kind", out var pKind) ? pKind.GetString() ?? "Node" : "Node";
                var label = elem.TryGetProperty("label", out var pLbl) ? pLbl.GetString() ?? string.Empty : string.Empty;
                if (!string.IsNullOrWhiteSpace(label))
                {
                    items.Add(new VisionProposedElement(id, kind, SecretMasker.Mask(label), IsConfirmedByUser: false));
                }
            }
            return items;
        }
        catch (JsonException)
        {
            return Array.Empty<VisionProposedElement>();
        }
    }
}
