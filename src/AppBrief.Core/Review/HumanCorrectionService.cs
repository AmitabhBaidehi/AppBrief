using System.Text.Json;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Security;

namespace AppBrief.Core.Review;

public enum ReviewAction
{
    Accepted,
    Rejected,
    Edited,
    Approved
}

public sealed record HumanCorrectionRecord(
    string CorrectionId,
    string TargetEntityId,
    string NaturalKey,
    string SourceContentHash,
    ReviewAction Action,
    FactLayer Layer,
    string ReviewerId,
    DateTimeOffset TimestampUtc,
    string? OriginalValue,
    string? CorrectedValue,
    string? Comment,
    bool NeedsReview = false);

public sealed record AuditTrailEntry(
    string AuditId,
    string Actor,
    DateTimeOffset TimestampUtc,
    string TargetItem,
    string Action,
    string Result);

/// <summary>
/// Append-only human correction overlay, source-hash invalidation, and audit trail (FR-FAC-11, FR-REV-01..03, FR-AUD-01..02).
/// </summary>
public sealed class HumanCorrectionService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };
    private readonly string _correctionsPath;
    private readonly string _auditPath;
    private readonly TimeProvider _timeProvider;

    public HumanCorrectionService(string workspaceRoot, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);
        _correctionsPath = Path.Combine(workspaceRoot, "corrections.jsonl");
        _auditPath = Path.Combine(workspaceRoot, "audit-trail.jsonl");
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<HumanCorrectionRecord> RecordAsync(
        string targetEntityId,
        string naturalKey,
        string sourceContentHash,
        ReviewAction action,
        string reviewerId,
        string? originalValue,
        string? correctedValue,
        string? comment = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetEntityId);
        ArgumentException.ThrowIfNullOrWhiteSpace(naturalKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewerId);

        var layer = action == ReviewAction.Approved ? FactLayer.HumanApproved : FactLayer.UserCorrection;
        var now = _timeProvider.GetUtcNow();
        var record = new HumanCorrectionRecord(
            "corr-" + Guid.NewGuid().ToString("N"),
            targetEntityId,
            naturalKey,
            sourceContentHash ?? string.Empty,
            action,
            layer,
            SecretMasker.Mask(reviewerId),
            now,
            originalValue is null ? null : SecretMasker.Mask(originalValue),
            correctedValue is null ? null : SecretMasker.Mask(correctedValue),
            comment is null ? null : SecretMasker.Mask(comment),
            NeedsReview: false);

        await AppendJsonLineAsync(_correctionsPath, record, cancellationToken).ConfigureAwait(false);
        await AppendJsonLineAsync(_auditPath, new AuditTrailEntry(
            "aud-" + Guid.NewGuid().ToString("N"),
            record.ReviewerId,
            now,
            targetEntityId,
            action.ToString(),
            "Recorded"), cancellationToken).ConfigureAwait(false);

        return record;
    }

    public async Task<IReadOnlyList<HumanCorrectionRecord>> LoadAllAsync(CancellationToken cancellationToken = default)
        => await ReadJsonLinesAsync<HumanCorrectionRecord>(_correctionsPath, cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<AuditTrailEntry>> LoadAuditTrailAsync(CancellationToken cancellationToken = default)
        => await ReadJsonLinesAsync<AuditTrailEntry>(_auditPath, cancellationToken).ConfigureAwait(false);

    /// <summary>
    /// Reconciles latest human corrections against current extracted source hashes (FR-FAC-11).
    /// Same-hash reruns preserve Approved/Corrected state; changed source hashes flag NeedsReview.
    /// </summary>
    public async Task<IReadOnlyDictionary<string, HumanCorrectionRecord>> ReconcileWithRerunAsync(
        IReadOnlyDictionary<string, string> currentHashesByEntityId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(currentHashesByEntityId);
        var all = await LoadAllAsync(cancellationToken).ConfigureAwait(false);
        var latest = new Dictionary<string, HumanCorrectionRecord>(StringComparer.Ordinal);
        foreach (var item in all)
        {
            latest[item.TargetEntityId] = item;
        }

        foreach (var key in latest.Keys.ToList())
        {
            var rec = latest[key];
            if (currentHashesByEntityId.TryGetValue(key, out var newHash)
                && !string.Equals(rec.SourceContentHash, newHash, StringComparison.OrdinalIgnoreCase))
            {
                latest[key] = rec with { NeedsReview = true };
            }
        }

        return latest;
    }

    private static async Task AppendJsonLineAsync<T>(string path, T item, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var line = JsonSerializer.Serialize(item, JsonOptions) + Environment.NewLine;
        await File.AppendAllTextAsync(path, line, ct).ConfigureAwait(false);
    }

    private static async Task<IReadOnlyList<T>> ReadJsonLinesAsync<T>(string path, CancellationToken ct)
    {
        if (!File.Exists(path)) return Array.Empty<T>();
        var lines = await File.ReadAllLinesAsync(path, ct).ConfigureAwait(false);
        var list = new List<T>();
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var obj = JsonSerializer.Deserialize<T>(line, JsonOptions);
            if (obj is not null) list.Add(obj);
        }
        return list;
    }
}
