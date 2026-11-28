using AppBrief.Contracts.Documents;

namespace AppBrief.Documents.Catalog;

public sealed record RecoveryDocumentMapping(
    string DeliverableId,
    int? LegacyGeneratorId,
    string LegacyName,
    string? ExistingOutputReference);

public sealed record RecoveryDiagramMapping(
    string DeliverableId,
    string? ExistingOutputReference);

public sealed record RecoveryDeliverablePlanCounts(
    int DocumentRows,
    int DiagramRows,
    IReadOnlyDictionary<string, int> DocumentStatuses,
    IReadOnlyDictionary<string, int> DiagramStatuses)
{
    public int DocumentStatusRows => DocumentStatuses.Values.Sum();
    public int DiagramStatusRows => DiagramStatuses.Values.Sum();
}

/// <summary>Maps the legacy numeric generator registry to the Recovery v1.2 deliverable IDs.</summary>
public static class RecoveryDeliverableMapping
{
    public static IReadOnlyList<RecoveryDocumentMapping> Documents { get; } = Array.AsReadOnly(new[]
    {
        new RecoveryDocumentMapping("D01", 16, "Project Overview", null),
        new RecoveryDocumentMapping("D02", 1, "Inventory and Technology Stack", null),
        new RecoveryDocumentMapping("D03", 10, "Reverse-engineered SRS", null),
        new RecoveryDocumentMapping("D04", 11, "High-Level Design", null),
        new RecoveryDocumentMapping("D05", 12, "Low-Level Design", null),
        new RecoveryDocumentMapping("D06", 2, "Database Documentation", null),
        new RecoveryDocumentMapping("D07", 3, "Code Structure and Architecture", null),
        new RecoveryDocumentMapping("D08", 4, "Interfaces, APIs and Integrations", null),
        new RecoveryDocumentMapping("D09", 5, "Roles and Security", null),
        new RecoveryDocumentMapping("D10", 15, "Gaps, Risks and Open Questions", null)
    });

    public static IReadOnlyList<RecoveryDiagramMapping> Diagrams { get; } = Array.AsReadOnly(new[]
    {
        new RecoveryDiagramMapping("G01", "D06 / Database Documentation / Section 8: Entity-Relationship Diagrams"),
        new RecoveryDiagramMapping("G02", "G02-System_Context.svg"),
        new RecoveryDiagramMapping("G03", "G03-Component_Dependency.svg")
    });

    public static string UserVisibleDocumentId(string documentId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentId);
        var legacy = Documents.FirstOrDefault(item =>
            item.LegacyGeneratorId is { } number
            && string.Equals(documentId, $"DOC-{number:00}", StringComparison.OrdinalIgnoreCase));
        return legacy?.DeliverableId ?? documentId;
    }
}

/// <summary>Builds the fixed-order Recovery v1.2 plan from the legacy generator registry and current run statuses.</summary>
public static class RecoveryDeliverablePlanBuilder
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
    {
        "Planned", "Generating", "Generated", "NeedsReview", "Failed", "NotSupportedYet", "Skipped"
    };

    public static DeliverablePlan Build(
        string projectId,
        IReadOnlyDictionary<string, string>? documentStatuses = null,
        IReadOnlyDictionary<string, string>? diagramStatuses = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
        var defaults = DeliverablePlanDefaults.Create(projectId);
        var documentMapping = RecoveryDeliverableMapping.Documents.ToDictionary(item => item.DeliverableId, StringComparer.Ordinal);
        var diagramMapping = RecoveryDeliverableMapping.Diagrams.ToDictionary(item => item.DeliverableId, StringComparer.Ordinal);
        ValidateOverrides(documentStatuses, documentMapping.Keys, nameof(documentStatuses));
        ValidateOverrides(diagramStatuses, diagramMapping.Keys, nameof(diagramStatuses));

        var documents = defaults.PlannedDocuments.Select(item =>
        {
            var mapping = documentMapping[item.DeliverableId];
            var registered = mapping.LegacyGeneratorId is { } legacyId && DocumentGeneratorRegistry.IsRegistered(legacyId);
            var status = ResolveStatus(documentStatuses, item.DeliverableId, registered ? "Planned" : "NotSupportedYet");
            return item with { Status = status };
        }).ToArray();

        var diagrams = defaults.PlannedDiagrams.Select(item => item with
        {
            Status = ResolveStatus(diagramStatuses, item.DeliverableId, "Planned")
        }).ToArray();

        return defaults with { PlannedDocuments = documents, PlannedDiagrams = diagrams };
    }

    public static RecoveryDeliverablePlanCounts CountRows(DeliverablePlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return new RecoveryDeliverablePlanCounts(
            plan.PlannedDocuments.Count,
            plan.PlannedDiagrams.Count,
            CountStatuses(plan.PlannedDocuments),
            CountStatuses(plan.PlannedDiagrams));
    }

    private static string ResolveStatus(IReadOnlyDictionary<string, string>? overrides, string id, string fallback)
    {
        if (overrides is null || !overrides.TryGetValue(id, out var status))
        {
            return fallback;
        }

        if (!ValidStatuses.Contains(status))
        {
            throw new ArgumentException($"Status '{status}' is not supported by the deliverable-plan contract.", nameof(overrides));
        }

        return status;
    }

    private static void ValidateOverrides(
        IReadOnlyDictionary<string, string>? overrides,
        IEnumerable<string> validIds,
        string parameterName)
    {
        if (overrides is null)
        {
            return;
        }

        var allowedIds = new HashSet<string>(validIds, StringComparer.Ordinal);
        var unknownId = overrides.Keys.FirstOrDefault(id => !allowedIds.Contains(id));
        if (unknownId is not null)
        {
            throw new ArgumentException($"Deliverable status was supplied for unknown ID '{unknownId}'.", parameterName);
        }
    }

    private static IReadOnlyDictionary<string, int> CountStatuses(IEnumerable<PlannedDeliverable> items) =>
        items.GroupBy(item => item.Status, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
}
