namespace AppBrief.Diagrams.Rendering;

/// <summary>
/// Result of evaluating diagram dimensions against page targets.
/// </summary>
public sealed record PagePlanResult(
    PageTarget Target,
    double Scale,
    double MinEffectiveFontSizePt,
    bool NeedsSplit,
    string? NeedsSplitReason = null);

/// <summary>
/// Page planner evaluating diagram width against print layout standards.
/// Evaluates A4 Landscape first; if effective text font size falls below 9 pt, promotes to WIDE (A3-equiv).
/// If font size still falls below 9 pt on WIDE, marks diagram as NeedsSplit (FR-DGM-05).
/// </summary>
public sealed class PagePlanner
{
    // Content widths in mm
    public const double A4LandscapeContentWidthMm = 257.0; // 728.5 pt
    public const double WideContentWidthMm = 380.0;        // 1077.2 pt (A3 equivalent)

    public static readonly PageTarget A4Landscape = new("A4 Landscape", A4LandscapeContentWidthMm, 170.0, true);
    public static readonly PageTarget WideLandscape = new("WIDE", WideContentWidthMm, 257.0, true);

    /// <summary>
    /// Evaluates scene dimensions and minimum font size against page targets.
    /// </summary>
    public PagePlanResult Plan(double diagramWidthPx, double minOriginalFontSizePt = 10.0)
    {
        // 1. Try A4 Landscape
        double a4Scale = Math.Min(1.0, ((A4LandscapeContentWidthMm / 25.4) * 72.0) / diagramWidthPx);
        double a4EffectiveFont = minOriginalFontSizePt * a4Scale;

        if (a4EffectiveFont >= 9.0 - 0.01)
        {
            return new PagePlanResult(A4Landscape, a4Scale, a4EffectiveFont, false);
        }

        // 2. Promote to WIDE (380mm content width)
        double wideScale = Math.Min(1.0, ((WideContentWidthMm / 25.4) * 72.0) / diagramWidthPx);
        double wideEffectiveFont = minOriginalFontSizePt * wideScale;

        if (wideEffectiveFont >= 9.0 - 0.01)
        {
            return new PagePlanResult(WideLandscape, wideScale, wideEffectiveFont, false);
        }

        // 3. Diagram is too dense even for WIDE - mark NeedsSplit
        return new PagePlanResult(
            WideLandscape,
            wideScale,
            wideEffectiveFont,
            NeedsSplit: true,
            NeedsSplitReason: $"Diagram width {diagramWidthPx:F1}px causes minimum font size to drop to {wideEffectiveFont:F1}pt (< 9.0pt) even on WIDE format. Diagram requires automatic partitioning into focused sub-diagrams.");
    }
}
