using AppBrief.Contracts.Facts;

namespace AppBrief.Contracts.Diagrams;

/// <summary>
/// Node element within a deterministic diagram graph (FR-DGM-01).
/// </summary>
/// <param name="Id">Deterministic identifier bound to a fact in the Fact Store.</param>
/// <param name="Label">Display text for the node title.</param>
/// <param name="Layer">Layer classification for theme tokens.</param>
/// <param name="GroupId">Optional parent group or container identifier.</param>
/// <param name="BodyLines">Optional secondary content lines (e.g. table columns in ERD diagrams).</param>
public sealed record DiagramNode(
    EntityId Id,
    string Label,
    DiagramLayer Layer,
    string? GroupId = null,
    IReadOnlyList<string>? BodyLines = null);
