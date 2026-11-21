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

    // Typography (Official SIL OFL 1.1 fonts per SRS Section 10)
    public string FontBody { get; init; } = "Inter, -apple-system, sans-serif";
    public string FontTitle { get; init; } = "Source Serif 4, Georgia, serif";

    public double TitleFontSizePt { get; init; } = 15.0;
    public double CaptionFontSizePt { get; init; } = 10.0;
    public double GroupTitleFontSizePt { get; init; } = 11.5;
    public double NodeTitleFontSizePt { get; init; } = 10.0;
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

    /// <summary>
    /// Lighter tint for group/band background containers.
    /// </summary>
    public LayerStyle GetGroupStyle(DiagramLayer layer) => layer switch
    {
        DiagramLayer.Presentation => new LayerStyle("#F0F5FA", "#B8D2EB", InkPrimary),
        DiagramLayer.BusinessAndServices => new LayerStyle("#F2F7F0", "#B2D3B8", InkPrimary),
        DiagramLayer.Data => new LayerStyle("#FAF6EF", "#DFCA9B", InkPrimary),
        DiagramLayer.Integration => new LayerStyle("#F6F3FB", "#C8BFDE", InkPrimary),
        DiagramLayer.Infrastructure => new LayerStyle("#F8F8F8", "#C4C4C4", InkPrimary),
        _ => new LayerStyle("#FAF6EC", "#E3DCC8", InkPrimary)
    };
}
