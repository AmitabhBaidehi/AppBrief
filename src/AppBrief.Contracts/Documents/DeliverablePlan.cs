namespace AppBrief.Contracts.Documents;

public sealed record DeliverablePlan(
    string ProjectId,
    IReadOnlyList<PlannedDeliverable> PlannedDocuments,
    IReadOnlyList<PlannedDeliverable> PlannedDiagrams,
    IReadOnlyList<PlannedAsset> Assets);

public sealed record PlannedDeliverable(
    string DeliverableId,
    string Name,
    string Priority,
    string Status);

public sealed record PlannedAsset(
    string AssetId,
    string FileName,
    string Extension,
    string ParseStatus,
    string Version,
    string ContentHash,
    string? SupersedesAssetId = null);

public static class DeliverablePlanDefaults
{
    public static DeliverablePlan Create(string projectId) => new(
        projectId,
        new PlannedDeliverable[]
        {
            new("D01", "Project Overview", "P0", "Planned"),
            new("D02", "Inventory & Technology Stack", "P0", "Planned"),
            new("D03", "Reverse-engineered SRS", "P0", "Planned"),
            new("D04", "HLD / SAD", "P0", "Planned"),
            new("D05", "LLD", "P0", "Planned"),
            new("D06", "Database Documentation", "P0", "Planned"),
            new("D07", "Code Structure & Architecture", "P0", "Planned"),
            new("D08", "Interfaces & Integrations", "P0", "Planned"),
            new("D09", "Roles & Security", "P0", "Planned"),
            new("D10", "Gaps & Risks", "P0", "Planned")
        },
        new PlannedDeliverable[]
        {
            new("G01", "Database ERD", "P0", "Planned"),
            new("G02", "System Context", "P0", "Planned"),
            new("G03", "Component / Project Dependency", "P0", "Planned")
        },
        Array.Empty<PlannedAsset>());
}
