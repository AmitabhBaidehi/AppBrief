using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using AppBrief.Core.Identity;

namespace AppBrief.App.Services;

/// <summary>What the last real calls did with one provider/model pair.</summary>
public sealed record ModelHealthEntry(
    string ProviderId,
    string ModelTag,
    bool Retired,
    string? LastErrorCode,
    string? LastErrorDetail,
    DateTimeOffset? LastFailureUtc,
    DateTimeOffset? CooldownUntilUtc,
    DateTimeOffset? LastSuccessUtc);

/// <summary>
/// Records the provider/model outcome of real generation calls so the settings screen can show
/// retired models and models that are still cooling down instead of guessing.
/// </summary>
public sealed class ModelHealthStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private readonly string _path;
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<string, ModelHealthEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public ModelHealthStore(string? directory = null, TimeProvider? timeProvider = null)
    {
        var root = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ProductIdentity.Instance.Name);
        _path = Path.Combine(root, "model-health.json");
        _timeProvider = timeProvider ?? TimeProvider.System;
        Load();
    }

    /// <summary>All known entries for one provider.</summary>
    public IReadOnlyList<ModelHealthEntry> Snapshot(string providerId) =>
        _entries.Values.Where(entry => entry.ProviderId.Equals(providerId, StringComparison.OrdinalIgnoreCase)).ToArray();

    /// <summary>Records a router status line ("SUCCESS:" or "FAILOVER:") that a run already reported.</summary>
    public void RecordRouterStatus(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var now = _timeProvider.GetUtcNow();
        if (message.StartsWith("FAILOVER:", StringComparison.Ordinal))
        {
            var parts = message["FAILOVER:".Length..].Split('|', 3);
            if (parts.Length == 3)
            {
                RecordFailure(parts[0], parts[1], parts[2], now);
            }
        }
        else if (message.StartsWith("SUCCESS:", StringComparison.Ordinal))
        {
            var parts = message["SUCCESS:".Length..].Split('|', 2);
            if (parts.Length == 2)
            {
                RecordSuccess(parts[0], parts[1], now);
            }
        }
    }

    /// <summary>Resets retirement and cooldown for a pair that answered successfully.</summary>
    public void RecordSuccess(string providerId, string modelTag, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(providerId) || string.IsNullOrWhiteSpace(modelTag))
        {
            return;
        }

        _entries[Key(providerId, modelTag)] = new ModelHealthEntry(
            providerId, modelTag, Retired: false, LastErrorCode: null, LastErrorDetail: null,
            LastFailureUtc: null, CooldownUntilUtc: null, LastSuccessUtc: now);
        Persist();
    }

    /// <summary>Records the failure detail the router reported and the cooldown the router applied.</summary>
    public void RecordFailure(string providerId, string modelTag, string detail, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(providerId) || string.IsNullOrWhiteSpace(modelTag))
        {
            return;
        }

        var code = ReadCode(detail);
        var detailText = detail.Length > 240 ? detail[..240] : detail;
        var retired = IsRetired(code, detailText);
        var cooldown = retired ? (DateTimeOffset?)null : now + CooldownFor(code, detailText);
        _entries[Key(providerId, modelTag)] = new ModelHealthEntry(
            providerId, modelTag, retired, code, detailText, now, cooldown, LastSuccessUtc: null);
        Persist();
    }

    private static bool IsRetired(string? code, string detail) =>
        code is "HTTP_404" or "MODEL_REQUIRED"
        || (code is "HTTP_400" && !LooksLikeOversizedRequest(detail));

    private static bool LooksLikeOversizedRequest(string detail) =>
        detail.Contains("too large", StringComparison.OrdinalIgnoreCase)
        || detail.Contains("context length", StringComparison.OrdinalIgnoreCase)
        || detail.Contains("token limit", StringComparison.OrdinalIgnoreCase)
        || detail.Contains("tokens per minute", StringComparison.OrdinalIgnoreCase)
        || detail.Contains("max_tokens", StringComparison.OrdinalIgnoreCase);

    private static TimeSpan CooldownFor(string? code, string detail)
    {
        if (LooksLikeOversizedRequest(detail))
        {
            return TimeSpan.FromSeconds(15);
        }

        return code switch
        {
            "TIMEOUT" => TimeSpan.FromMinutes(10),
            "HTTP_429" => TimeSpan.FromSeconds(60),
            "HTTP_503" or "NETWORK_ERROR" or "RETRY_EXHAUSTED" => TimeSpan.FromSeconds(30),
            _ => TimeSpan.FromSeconds(90)
        };
    }

    private static string? ReadCode(string detail)
    {
        var colon = detail.IndexOf(':', StringComparison.Ordinal);
        var code = (colon > 0 ? detail[..colon] : detail).Trim();
        return code.Length == 0 ? null : code.ToUpperInvariant();
    }

    private static string Key(string providerId, string modelTag) => $"{providerId}|{modelTag}";

    private void Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return;
            }

            var stored = JsonSerializer.Deserialize<List<ModelHealthEntry>>(File.ReadAllText(_path), Options);
            if (stored is null)
            {
                return;
            }

            foreach (var entry in stored)
            {
                if (!string.IsNullOrWhiteSpace(entry.ProviderId) && !string.IsNullOrWhiteSpace(entry.ModelTag))
                {
                    _entries[Key(entry.ProviderId, entry.ModelTag)] = entry;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Status history is informational: a damaged file never blocks the app.
            System.Diagnostics.Debug.WriteLine($"Model health file ignored ({ex.GetType().Name}).");
        }
    }

    private void Persist()
    {
        try
        {
            lock (_gate)
            {
                var directory = Path.GetDirectoryName(_path);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var temp = _path + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(_entries.Values.ToArray(), Options));
                File.Move(temp, _path, true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // In-memory status still works when the file cannot be written.
            System.Diagnostics.Debug.WriteLine($"Model health file not written ({ex.GetType().Name}).");
        }
    }
}
