using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Scene;

namespace AppBrief.Diagrams.Routing;

/// <summary>
/// Geometric rectangle used for obstacle bounding boxes and collision checks.
/// </summary>
public readonly record struct RoutingBox(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;
    public double Bottom => Y + Height;

    public bool Contains(double px, double py)
    {
        return px >= X && px <= Right && py >= Y && py <= Bottom;
    }

    public RoutingBox Inflate(double margin)
    {
        return new RoutingBox(X - margin, Y - margin, Width + (margin * 2.0), Height + (margin * 2.0));
    }
}

/// <summary>
/// Connector route request specifying endpoints, preferred exit/entry directions, and label.
/// </summary>
public sealed record RouteRequest(
    EntityId SourceId,
    EntityId TargetId,
    RoutingBox SourceBox,
    RoutingBox TargetBox,
    string? Label = null,
    bool IsDashed = false);

/// <summary>
/// Result of routing a connector: pure orthogonal points and placed label point.
/// </summary>
public sealed record RouteResult(
    EntityId SourceId,
    EntityId TargetId,
    IReadOnlyList<(double X, double Y)> Points,
    (double X, double Y)? LabelPosition = null,
    bool RouteSucceeded = true,
    bool IsLabelPadded = false);

/// <summary>
/// Contract for obstacle-aware pure 90° Manhattan edge routers (FR-DGM-02, AT-04).
/// </summary>
public interface IEdgeRouter
{
    /// <summary>
    /// Routes all connectors avoiding all obstacles, group title strips, and keeping strictly orthogonal segments.
    /// </summary>
    IReadOnlyList<RouteResult> Route(
        IReadOnlyList<RouteRequest> requests,
        IReadOnlyList<RoutingBox> obstacles,
        IReadOnlyList<RoutingBox> groupTitleStrips,
        double canvasWidth,
        double canvasHeight);
}
