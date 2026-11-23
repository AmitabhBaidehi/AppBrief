namespace AppBrief.Contracts.Analysis;

/// <summary>
/// Definition and metadata for a clustered subject area per FR-DB-06.
/// </summary>
public sealed record SubjectArea(
    string AreaId,
    string Name,
    string Description,
    IReadOnlyList<string> TableNames,
    IReadOnlyList<string> ExternalConnections);

/// <summary>
/// Relationship connecting two subject areas in the overview diagram.
/// </summary>
public sealed record SubjectAreaDependency(
    string SourceAreaId,
    string TargetAreaId,
    int ConnectionCount,
    IReadOnlyList<string> ForeignKeys);
