namespace AppBrief.Diagrams.Rendering;

/// <summary>
/// Target page model specifying dimensions in millimeters and orientation (FR-EXP-04, NFR-PRF-06).
/// </summary>
public sealed record PageTarget(
    string Name,
    double ContentWidthMm,
    double ContentHeightMm,
    bool IsLandscape = false)
{
    public static readonly PageTarget A4Portrait = new("A4 Portrait", 170.0, 257.0, false);
    public static readonly PageTarget A4Landscape = new("A4 Landscape", 257.0, 170.0, true);
    public static readonly PageTarget LetterPortrait = new("Letter Portrait", 175.0, 240.0, false);
    public static readonly PageTarget LetterLandscape = new("Letter Landscape", 240.0, 175.0, true);

    /// <summary>
    /// Computes the effective font size in points when a diagram of original pixel width is scaled to fit the content width.
    /// (1 inch = 25.4 mm = 72 pt = 96 px default display DPI).
    /// </summary>
    public double ComputeEffectiveFontSizePt(double diagramWidthPx, double originalFontSizePt)
    {
        if (diagramWidthPx <= 0) return originalFontSizePt;
        double targetWidthPoints = (ContentWidthMm / 25.4) * 72.0;
        double scale = Math.Min(1.0, targetWidthPoints / diagramWidthPx);
        return originalFontSizePt * scale;
    }
}
