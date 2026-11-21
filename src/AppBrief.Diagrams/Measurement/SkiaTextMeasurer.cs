using SkiaSharp;

namespace AppBrief.Diagrams.Measurement;

/// <summary>
/// SkiaSharp-backed implementation of text measurement using official SIL OFL 1.1 fonts (Inter & Source Serif 4)
/// ensuring 100% metric parity between layout bounding box sizing and SVG/PNG rendering.
/// </summary>
public sealed class SkiaTextMeasurer : ITextMeasurer
{
    private readonly SKTypeface _interRegular;
    private readonly SKTypeface _interBold;
    private readonly SKTypeface _serifRegular;
    private readonly SKTypeface _serifBold;

    /// <summary>
    /// Initializes text measurer loading Inter and Source Serif 4 from assets/fonts folder or system fallback.
    /// </summary>
    /// <param name="fontFolderPath">Directory path containing font assets.</param>
    public SkiaTextMeasurer(string? fontFolderPath = null)
    {
        string baseDir = fontFolderPath ?? FindFontFolder();

        var interRegPath = Path.Combine(baseDir, "Inter-Regular.ttf");
        var interBoldPath = Path.Combine(baseDir, "Inter-Bold.ttf");
        var serifRegPath = Path.Combine(baseDir, "SourceSerif4-Regular.ttf");
        var serifBoldPath = Path.Combine(baseDir, "SourceSerif4-Bold.ttf");

        _interRegular = File.Exists(interRegPath)
            ? SKTypeface.FromFile(interRegPath)
            : SKTypeface.FromFamilyName("Inter", SKFontStyle.Normal);

        _interBold = File.Exists(interBoldPath)
            ? SKTypeface.FromFile(interBoldPath)
            : SKTypeface.FromFamilyName("Inter", SKFontStyle.Bold);

        _serifRegular = File.Exists(serifRegPath)
            ? SKTypeface.FromFile(serifRegPath)
            : SKTypeface.FromFamilyName("Source Serif 4", SKFontStyle.Normal);

        _serifBold = File.Exists(serifBoldPath)
            ? SKTypeface.FromFile(serifBoldPath)
            : SKTypeface.FromFamilyName("Source Serif 4", SKFontStyle.Bold);
    }

    /// <inheritdoc />
    public (double Width, double Height) MeasureText(string text, double fontSizePt, bool isBold = false)
    {
        return MeasureTextWithFont(text, fontSizePt, isSerif: false, isBold: isBold);
    }

    /// <summary>
    /// Measures text specifically allowing serif or sans-serif typography.
    /// </summary>
    public (double Width, double Height) MeasureTextWithFont(string text, double fontSizePt, bool isSerif = false, bool isBold = false)
    {
        if (string.IsNullOrEmpty(text))
        {
            return (0, 0);
        }

        var typeface = isSerif
            ? (isBold ? _serifBold : _serifRegular)
            : (isBold ? _interBold : _interRegular);

        // Standard point to pixel conversion: 1 pt = 1.3333 px at 96 DPI
        float pixelSize = (float)(fontSizePt * 1.33333333);
        using var font = new SKFont(typeface, pixelSize);
        using var paint = new SKPaint(font);

        var width = paint.MeasureText(text);
        var metrics = font.Metrics;
        var height = Math.Abs(metrics.Descent - metrics.Ascent);

        return (width, height);
    }

    public SKTypeface GetTypeface(bool isSerif, bool isBold)
    {
        return isSerif
            ? (isBold ? _serifBold : _serifRegular)
            : (isBold ? _interBold : _interRegular);
    }

    private static string FindFontFolder()
    {
        var current = AppDomain.CurrentDomain.BaseDirectory;
        var dir = new DirectoryInfo(current);
        while (dir != null)
        {
            var target = Path.Combine(dir.FullName, "assets", "fonts");
            if (Directory.Exists(target)) return target;
            dir = dir.Parent;
        }
        return "assets/fonts";
    }
}
