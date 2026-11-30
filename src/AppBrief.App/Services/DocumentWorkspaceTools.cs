using System.IO;
using System.Text.Json;
using AppBrief.Contracts.Facts;

namespace AppBrief.App.Services;

public sealed record FactInspectionResult(
    string EntityId,
    string EntityType,
    string Name,
    string Confidence,
    string ExtractionMethod,
    string SourceLocation);

public sealed record LockedSectionEdit(
    string DocumentId,
    string SectionTitle,
    string EditedText,
    DateTimeOffset LockedAtUtc);

/// <summary>
/// Provides Fact Inspector lookup (FR-UI-05, FR-DGM-08), Global Search (FR-UI-04),
/// and persistent Section Edit Locking (FR-GEN-11) for the Documents workspace.
/// </summary>
public sealed class DocumentWorkspaceTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _locksPath;
    private readonly TimeProvider _timeProvider;

    public DocumentWorkspaceTools(string workspaceRoot, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);
        _locksPath = Path.Combine(workspaceRoot, "section-locks.json");
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public static async Task<FactInspectionResult?> InspectFactAsync(
        IFactStore factStore,
        EntityId entityId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var fact = await factStore.GetFactByIdAsync(entityId, cancellationToken).ConfigureAwait(false);
        if (fact is null) return null;

        var loc = fact.Location.FilePath is not null
            ? $"{fact.Location.FilePath}:{fact.Location.LineNumber ?? 0}"
            : fact.Location.DatabaseObject ?? fact.Location.DocumentLocation ?? "-";

        return new FactInspectionResult(
            fact.Id.Value,
            fact.Type.ToString(),
            fact.Name,
            fact.Confidence.ToString(),
            fact.ExtractionMethod,
            loc);
    }

    public static async Task<IReadOnlyList<FactInspectionResult>> SearchFactsAsync(
        IFactStore factStore,
        string query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        if (string.IsNullOrWhiteSpace(query)) return Array.Empty<FactInspectionResult>();

        var needle = query.Trim();
        var results = new List<FactInspectionResult>();
        foreach (var type in new[] { EntityType.Feature, EntityType.Rule, EntityType.Type, EntityType.Table, EntityType.Procedure, EntityType.Requirement })
        {
            await foreach (var fact in factStore.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
            {
                if (fact.Name.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                    (fact.Location.FilePath?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false))
                {
                    var loc = fact.Location.FilePath ?? fact.Location.DatabaseObject ?? "-";
                    results.Add(new FactInspectionResult(fact.Id.Value, fact.Type.ToString(), fact.Name, fact.Confidence.ToString(), fact.ExtractionMethod, loc));
                    if (results.Count >= 50) return results;
                }
            }
        }
        return results;
    }

    public async Task LockSectionEditAsync(string documentId, string sectionTitle, string editedText, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionTitle);
        ArgumentNullException.ThrowIfNull(editedText);

        var list = (await LoadLockedSectionsAsync(cancellationToken).ConfigureAwait(false)).ToList();
        list.RemoveAll(x => string.Equals(x.DocumentId, documentId, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(x.SectionTitle, sectionTitle, StringComparison.OrdinalIgnoreCase));
        list.Add(new LockedSectionEdit(documentId, sectionTitle, editedText, _timeProvider.GetUtcNow()));

        var dir = Path.GetDirectoryName(_locksPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(_locksPath, JsonSerializer.Serialize(list, JsonOptions), cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<LockedSectionEdit>> LoadLockedSectionsAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_locksPath)) return Array.Empty<LockedSectionEdit>();
        var json = await File.ReadAllTextAsync(_locksPath, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Deserialize<List<LockedSectionEdit>>(json, JsonOptions) ?? new List<LockedSectionEdit>();
    }
}
