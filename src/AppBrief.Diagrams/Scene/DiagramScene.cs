using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;

namespace AppBrief.Diagrams.Scene;

/// <summary>
/// A text run positioned in the diagram scene.
/// </summary>
/// <param name="Text">String content.</param>
/// <param name="X">Left X position.</param>
/// <param name="Y">Baseline or top Y position.</param>
/// <param name="FontSizePt">Font size in points.</param>
/// <param name="ColorHex">Hex text color.</param>
/// <param name="IsBold">Whether font weight is bold.</param>
public sealed record SceneText(
    string Text,
    double X,
    double Y,
    double FontSizePt,
    string ColorHex,
    bool IsBold = false,
    double MeasuredWidth = 0.0,
    bool IsPadded = false);

/// <summary>
/// Fully positioned shape element in the diagram scene.
/// </summary>
/// <param name="Id">Entity identifier bound to this shape.</param>
/// <param name="X">Bounding left X coordinate.</param>
/// <param name="Y">Bounding top Y coordinate.</param>
/// <param name="Width">Bounding width.</param>
/// <param name="Height">Bounding height.</param>
/// <param name="FillHex">Background fill color.</param>
/// <param name="BorderHex">Border outline color.</param>
/// <param name="CornerRadius">Corner radius in pixels.</param>
/// <param name="TextRuns">Contained text runs.</param>
/// <param name="IsGroup">Whether shape acts as a group container.</param>
public sealed record SceneShape(
    EntityId Id,
    double X,
    double Y,
    double Width,
    double Height,
    string FillHex,
    string BorderHex,
    double CornerRadius,
    IReadOnlyList<SceneText> TextRuns,
    bool IsGroup = false);

/// <summary>
/// Positioned connector line between shapes.
/// </summary>
/// <param name="SourceId">Origin entity identifier.</param>
/// <param name="TargetId">Destination entity identifier.</param>
/// <param name="Points">Ordered list of waypoints forming orthogonal segments.</param>
/// <param name="StrokeHex">Line color.</param>
/// <param name="IsDashed">Whether dashed line.</param>
/// <param name="Label">Optional positioned edge label.</param>
public sealed record SceneConnector(
    EntityId SourceId,
    EntityId TargetId,
    IReadOnlyList<(double X, double Y)> Points,
    string StrokeHex,
    bool IsDashed,
    SceneText? Label = null);

/// <summary>
/// Fully resolved, positioned diagram scene ready for vector/raster rendering (FR-DGM-03).
/// </summary>
/// <param name="Title">Diagram title.</param>
/// <param name="Caption">Diagram one-line caption.</param>
/// <param name="AltText">Alternative accessibility description.</param>
/// <param name="TotalWidth">Total canvas width in pixels.</param>
/// <param name="TotalHeight">Total canvas height in pixels.</param>
/// <param name="Shapes">Positioned node and group shapes.</param>
/// <param name="Connectors">Positioned connector lines.</param>
/// <param name="LegendShapes">Optional legend items.</param>
public sealed record DiagramScene(
    string Title,
    string Caption,
    string AltText,
    double TotalWidth,
    double TotalHeight,
    IReadOnlyList<SceneShape> Shapes,
    IReadOnlyList<SceneConnector> Connectors,
    IReadOnlyList<SceneShape> LegendShapes,
    IReadOnlyList<SceneShape>? Groups = null,
    bool ExceedsBudget = false,
    string? BudgetExceededReason = null);
