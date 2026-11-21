using SkiaSharp;

namespace AppBrief.Diagrams.Measurement;

/// <summary>
/// SkiaSharp-backed implementation of text measurement ensuring identical metrics between layout and rendering.
/// </summary>
public sealed class SkiaTextMeasurer : ITextMeasurer
{
    private readonly SKTypeface _regularTypeface;
    private readonly SKTypeface _boldTypeface;

    /// <summary>
    /// Initializes text measurer from local font files or system fallback.
    /// </summary>
    /// <param name="fontFolderPath">Optional folder path containing font files.</param>
    public SkiaTextMeasurer(string? fontFolderPath = null)
    {
        if (fontFolderPath != null && Directory.Exists(fontFolderPath))
        {
            var regularPath = Path.Combine(fontFolderPath, "segoeui.ttf");
            var boldPath = Path.Combine(fontFolderPath, "segoeuib.ttf");

            _regularTypeface = File.Exists(regularPath)
                ? SKTypeface.FromFile(regularPath)
                : SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Normal);

            _boldTypeface = File.Exists(boldPath)
                ? SKTypeface.FromFile(boldPath)
                : SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold);
        }
        else
        {
            _regularTypeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Normal);
            _boldTypeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold);
        }
    }

    /// <inheritdoc />
    public (double Width, double Height) MeasureText(string text, double fontSizePt, bool isBold = false)
    {
        if (string.IsNullOrEmpty(text))
        {
            return (0, 0);
        }

        var typeface = isBold ? _boldTypeface : _regularTypeface;
        using var font = new SKFont(typeface, (float)fontSizePt);
        using var paint = new SKPaint(font);

        var width = paint.MeasureText(text);
        var metrics = font.Metrics;
        var height = Math.Abs(metrics.Descent - metrics.Ascent);

        return (width, height);
    }
}
