using AppBrief.Contracts.Facts;

namespace AppBrief.Contracts.Diagrams;

/// <summary>
/// Represents an architectural layer classification for consistent styling.
/// </summary>
public enum DiagramLayer
{
    /// <summary>
    /// Presentation layer (soft blue fill, steel blue border).
    /// </summary>
    Presentation,

    /// <summary>
    /// Business and services layer (sage fill, forest green border).
    /// </summary>
    BusinessAndServices,

    /// <summary>
    /// Data layer (warm sand fill, ochre border).
    /// </summary>
    Data,

    /// <summary>
    /// Integration and external dependencies (soft lavender fill, slate violet border).
    /// </summary>
    Integration,

    /// <summary>
    /// Infrastructure and cross-cutting components (light grey fill, dark grey border).
    /// </summary>
    Infrastructure
}

/// <summary>
/// Directional connector edge between two nodes.
/// </summary>
/// <param name="SourceId">Origin node entity identifier.</param>
/// <param name="TargetId">Destination node entity identifier.</param>
/// <param name="Label">Optional label for the connector.</param>
/// <param name="IsDashed">Whether connector is dashed (e.g. dependency vs call).</param>
public sealed record DiagramEdge(
    EntityId SourceId,
    EntityId TargetId,
    string? Label = null,
    bool IsDashed = false);

/// <summary>
/// Logical grouping container (e.g. subject area or architectural layer).
/// </summary>
/// <param name="Id">Group identifier.</param>
/// <param name="Title">Group display title.</param>
/// <param name="Layer">Optional layer token styling for this group.</param>
public sealed record DiagramGroup(
    string Id,
    string Title,
    DiagramLayer? Layer = null);

/// <summary>
/// Directional layout flow for diagrams.
/// </summary>
public enum DiagramDirection
{
    /// <summary>
    /// Left-to-right flow (flows, state transitions, pipelines).
    /// </summary>
    LeftToRight,

    /// <summary>
    /// Top-to-bottom flow (layered architecture, dependencies).
    /// </summary>
    TopToBottom
}

/// <summary>
/// Operational layout mode for diagram calculation.
/// </summary>
public enum LayoutMode
{
    /// <summary>
    /// Topological layered Sugiyama layout (default for dependency graphs, flows).
    /// </summary>
    Layered,

    /// <summary>
    /// Stacked layer bands container mode for technology maps and multi-tier architectures.
    /// </summary>
    Bands
}

/// <summary>
/// Pure data structure representing a complete diagram (FR-DGM-01).
/// </summary>
/// <param name="Title">Title of the diagram.</param>
/// <param name="Caption">One-line summary caption.</param>
/// <param name="AltText">Alternative text description for accessibility (FR-DGM-11).</param>
/// <param name="Nodes">Collection of diagram nodes.</param>
/// <param name="Edges">Collection of directional edges.</param>
/// <param name="Groups">Optional container groupings.</param>
/// <param name="Direction">Layout flow direction.</param>
/// <param name="Mode">Layout mode (Layered or Bands).</param>
public sealed record DiagramGraph(
    string Title,
    string Caption,
    string AltText,
    IReadOnlyList<DiagramNode> Nodes,
    IReadOnlyList<DiagramEdge> Edges,
    IReadOnlyList<DiagramGroup> Groups,
    DiagramDirection Direction = DiagramDirection.TopToBottom,
    LayoutMode Mode = LayoutMode.Layered);

/// <summary>
/// Geometry for a positioned node computed by the layout engine.
/// </summary>
/// <param name="Node">Original diagram node.</param>
/// <param name="X">X coordinate.</param>
/// <param name="Y">Y coordinate.</param>
/// <param name="Width">Width of the rendered node shape.</param>
/// <param name="Height">Height of the rendered node shape.</param>
public sealed record PositionedNode(
    DiagramNode Node,
    double X,
    double Y,
    double Width,
    double Height);

/// <summary>
/// Geometry for a routed edge computed by the layout engine.
/// </summary>
/// <param name="Edge">Original diagram edge.</param>
/// <param name="Points">Ordered sequence of 2D waypoints.</param>
public sealed record PositionedEdge(
    DiagramEdge Edge,
    IReadOnlyList<(double X, double Y)> Points);

/// <summary>
/// Fully calculated diagram layout ready for vector rendering.
/// </summary>
/// <param name="Graph">Source diagram graph.</param>
/// <param name="Width">Total bounding width.</param>
/// <param name="Height">Total bounding height.</param>
/// <param name="Nodes">Positioned nodes.</param>
/// <param name="Edges">Routed edges.</param>
/// <param name="ExceedsBudget">Whether the diagram dimensions exceeded width/height budget.</param>
/// <param name="BudgetExceededReason">Reason when layout exceeds target budget.</param>
public sealed record PositionedDiagram(
    DiagramGraph Graph,
    double Width,
    double Height,
    IReadOnlyList<PositionedNode> Nodes,
    IReadOnlyList<PositionedEdge> Edges,
    bool ExceedsBudget = false,
    string? BudgetExceededReason = null);

/// <summary>
/// Layout engine interface abstracting MSAGL and the fallback Sugiyama engine (FR-DGM-02, D3).
/// </summary>
public interface ILayoutEngine
{
    /// <summary>
    /// Calculates node positions and orthogonal edge routes for the input diagram graph.
    /// </summary>
    /// <param name="graph">Data graph of nodes and edges.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Computed positioned diagram.</returns>
    ValueTask<PositionedDiagram> ComputeLayoutAsync(DiagramGraph graph, CancellationToken cancellationToken = default);
}

/// <summary>
/// Renderer producing vector SVG and raster PNG outputs from positioned diagrams (FR-DGM-03).
/// </summary>
public interface IDiagramRenderer
{
    /// <summary>
    /// Renders the positioned diagram as an SVG string.
    /// </summary>
    /// <param name="diagram">Positioned diagram data.</param>
    /// <returns>SVG markup.</returns>
    string RenderSvg(PositionedDiagram diagram);

    /// <summary>
    /// Renders the positioned diagram into PNG image bytes.
    /// </summary>
    /// <param name="diagram">Positioned diagram data.</param>
    /// <param name="dpi">Target DPI (default 300 for print).</param>
    /// <returns>PNG byte array.</returns>
    byte[] RenderPng(PositionedDiagram diagram, int dpi = 300);
}

/// <summary>Rendered diagram payload passed across application and document layers.</summary>
public sealed record DiagramImageArtifact(string Svg, ReadOnlyMemory<byte> Png, string AltText, double Width, double Height, string? DrawIoXml = null);

/// <summary>Creates export-ready diagram artifacts without coupling document writers to a layout engine.</summary>
public interface IDiagramArtifactService
{
    /// <summary>Builds a deterministic layout and returns vector and raster output for a graph.</summary>
    ValueTask<DiagramImageArtifact> RenderAsync(DiagramGraph graph, CancellationToken cancellationToken = default);
}
