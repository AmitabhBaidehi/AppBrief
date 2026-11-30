using System.IO;
using System.Text.Json;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Security;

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

public sealed record SectionReviewComment(
    string CommentId,
    string DocumentId,
    string SectionTitle,
    string Author,
    string CommentText,
    DateTimeOffset CreatedAtUtc);

public sealed record AuditTrailEntry(
    DateTimeOffset TimestampUtc,
    string Actor,
    string Action,
    string AffectedItem,
    string Result);

public sealed record RunHistoryEntry(
    string RunId,
    DateTimeOffset StartedAtUtc,
    double DurationSeconds,
    string Outcome,
    double QualityScorePercent);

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

    public async Task<SectionReviewComment> AddReviewCommentAsync(
        string documentId,
        string sectionTitle,
        string author,
        string commentText,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionTitle);
        ArgumentException.ThrowIfNullOrWhiteSpace(commentText);

        var workspaceRoot = Path.GetDirectoryName(_locksPath)!;
        var commentsPath = Path.Combine(workspaceRoot, "review-comments.json");
        var list = (await LoadReviewCommentsAsync(cancellationToken).ConfigureAwait(false)).ToList();
        var comment = new SectionReviewComment(
            Guid.NewGuid().ToString("N")[..8],
            documentId,
            sectionTitle,
            string.IsNullOrWhiteSpace(author) ? "Reviewer" : author.Trim(),
            SecretMasker.Mask(commentText.Trim()),
            _timeProvider.GetUtcNow());
        list.Add(comment);
        Directory.CreateDirectory(workspaceRoot);
        await File.WriteAllTextAsync(commentsPath, JsonSerializer.Serialize(list, JsonOptions), cancellationToken).ConfigureAwait(false);
        await RecordAuditEntryAsync(comment.Author, "AddReviewComment", $"{documentId}:{sectionTitle}", "Recorded", cancellationToken).ConfigureAwait(false);
        return comment;
    }

    public async Task<IReadOnlyList<SectionReviewComment>> LoadReviewCommentsAsync(CancellationToken cancellationToken = default)
    {
        var commentsPath = Path.Combine(Path.GetDirectoryName(_locksPath)!, "review-comments.json");
        if (!File.Exists(commentsPath)) return Array.Empty<SectionReviewComment>();
        var json = await File.ReadAllTextAsync(commentsPath, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Deserialize<List<SectionReviewComment>>(json, JsonOptions) ?? new List<SectionReviewComment>();
    }

    public async Task RecordAuditEntryAsync(
        string actor,
        string action,
        string affectedItem,
        string result,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        var workspaceRoot = Path.GetDirectoryName(_locksPath)!;
        var auditPath = Path.Combine(workspaceRoot, "audit-log.jsonl");
        Directory.CreateDirectory(workspaceRoot);
        var entry = new AuditTrailEntry(
            _timeProvider.GetUtcNow(),
            string.IsNullOrWhiteSpace(actor) ? Environment.UserName : actor.Trim(),
            SecretMasker.Mask(action.Trim()),
            SecretMasker.Mask(affectedItem ?? string.Empty),
            SecretMasker.Mask(result ?? "OK"));
        var line = JsonSerializer.Serialize(entry) + Environment.NewLine;
        await File.AppendAllTextAsync(auditPath, line, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AuditTrailEntry>> LoadAuditTrailAsync(CancellationToken cancellationToken = default)
    {
        var auditPath = Path.Combine(Path.GetDirectoryName(_locksPath)!, "audit-log.jsonl");
        if (!File.Exists(auditPath)) return Array.Empty<AuditTrailEntry>();
        var lines = await File.ReadAllLinesAsync(auditPath, cancellationToken).ConfigureAwait(false);
        var entries = new List<AuditTrailEntry>();
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var item = JsonSerializer.Deserialize<AuditTrailEntry>(line);
            if (item is not null) entries.Add(item);
        }
        return entries;
    }

    public async Task RecordRunHistoryAsync(RunHistoryEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var workspaceRoot = Path.GetDirectoryName(_locksPath)!;
        var historyPath = Path.Combine(workspaceRoot, "run-history.json");
        var list = (await LoadRunHistoryAsync(cancellationToken).ConfigureAwait(false)).ToList();
        list.Insert(0, entry);
        Directory.CreateDirectory(workspaceRoot);
        await File.WriteAllTextAsync(historyPath, JsonSerializer.Serialize(list, JsonOptions), cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<RunHistoryEntry>> LoadRunHistoryAsync(CancellationToken cancellationToken = default)
    {
        var historyPath = Path.Combine(Path.GetDirectoryName(_locksPath)!, "run-history.json");
        if (!File.Exists(historyPath)) return Array.Empty<RunHistoryEntry>();
        var json = await File.ReadAllTextAsync(historyPath, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Deserialize<List<RunHistoryEntry>>(json, JsonOptions) ?? new List<RunHistoryEntry>();
    }

    public static async Task ExportProfileAsync<T>(string filePath, T profile, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(profile);
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(profile, JsonOptions), cancellationToken).ConfigureAwait(false);
    }

    public static async Task<T?> ImportProfileAsync<T>(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!File.Exists(filePath)) return default;
        var json = await File.ReadAllTextAsync(filePath, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Deserialize<T>(json, JsonOptions);
    }
}
