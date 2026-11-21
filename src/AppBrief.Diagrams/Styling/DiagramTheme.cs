using AppBrief.Contracts.Diagrams;

namespace AppBrief.Diagrams.Styling;

/// <summary>
/// Color and style specifications for an individual architectural layer.
/// </summary>
/// <param name="FillHex">Shape fill hex color.</param>
/// <param name="BorderHex">Shape stroke/border hex color.</param>
/// <param name="TextHex">Text color on this fill.</param>
public sealed record LayerStyle(string FillHex, string BorderHex, string TextHex);

/// <summary>
/// Theme definition for diagram rendering adhering to the Forest and Cream design tokens.
/// </summary>
public sealed class DiagramTheme
{
    /// <summary>
    /// Default canonical Forest and Cream theme instance.
    /// </summary>
    public static readonly DiagramTheme Default = new();

    // Canvas tokens
    public string BackgroundCream { get; init; } = "#FAF6EC";
    public string PaperContent { get; init; } = "#FFFDF8";
    public string InkPrimary { get; init; } = "#1C2B24";
    public string TextMuted { get; init; } = "#5F6B62";
    public string BorderDefault { get; init; } = "#E3DCC8";
    public string ForestHeader { get; init; } = "#12372A";

    // Geometry tokens
    public double NodeCornerRadius { get; init; } = 8.0;
    public double GroupCornerRadius { get; init; } = 12.0;

    // Typography
    public string FontBody { get; init; } = "Segoe UI, Inter, sans-serif";
    public string FontTitle { get; init; } = "Segoe UI, Source Serif 4, serif";

    public double TitleFontSizePt { get; init; } = 15.0;
    public double CaptionFontSizePt { get; init; } = 10.0;
    public double NodeTitleFontSizePt { get; init; } = 10.5;
    public double NodeBodyFontSizePt { get; init; } = 9.0;
    public double EdgeLabelFontSizePt { get; init; } = 8.5;
    public double LegendFontSizePt { get; init; } = 9.0;

    /// <summary>
    /// Layer styling tokens. Contrast tested >= 4.5:1 against InkPrimary (#1C2B24).
    /// </summary>
    public LayerStyle GetLayerStyle(DiagramLayer layer) => layer switch
    {
        DiagramLayer.Presentation => new LayerStyle("#D8E6F3", "#3C6E9E", InkPrimary),
        DiagramLayer.BusinessAndServices => new LayerStyle("#E4EDE0", "#1F6B4A", InkPrimary),
        DiagramLayer.Data => new LayerStyle("#F3EBDD", "#B7791F", InkPrimary),
        DiagramLayer.Integration => new LayerStyle("#EBE5F5", "#6B5B95", InkPrimary),
        DiagramLayer.Infrastructure => new LayerStyle("#EDEDED", "#4A5568", InkPrimary),
        _ => new LayerStyle("#FFFDF8", "#E3DCC8", InkPrimary)
    };
}
