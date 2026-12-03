using System.IO;
using System.Text.Json;
using AppBrief.Core.Identity;

namespace AppBrief.App.Services;

/// <summary>One model exactly as the provider's own list reported it.</summary>
public sealed record CachedModelOption(string Id, string Details);

/// <summary>The last live model list fetched for one provider, with the time it was fetched.</summary>
public sealed record ModelCatalogSnapshot(DateTimeOffset RefreshedAtUtc, IReadOnlyList<CachedModelOption> Models);

/// <summary>
/// Keeps the last live model list per provider so the settings screen can show real model ids
/// immediately and refresh them when they are an hour old.
/// </summary>
public sealed class ModelCatalogStore
{
    /// <summary>How long a fetched model list stays fresh.</summary>
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(1);

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private readonly string _path;
    private readonly Dictionary<string, ModelCatalogSnapshot> _snapshots = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public ModelCatalogStore(string? directory = null)
    {
        var root = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ProductIdentity.Instance.Name);
        _path = Path.Combine(root, "model-catalog.json");
        Load();
    }

    /// <summary>Loads the cached list for a provider, or null when none was fetched yet.</summary>
    public ModelCatalogSnapshot? Load(string providerId)
    {
        lock (_gate)
        {
            return _snapshots.TryGetValue(providerId, out var snapshot) ? snapshot : null;
        }
    }

    /// <summary>Gets a value indicating whether the cached list is missing or older than the refresh interval.</summary>
    public bool IsStale(string providerId, DateTimeOffset now)
    {
        var snapshot = Load(providerId);
        return snapshot is null || now - snapshot.RefreshedAtUtc >= RefreshInterval;
    }

    /// <summary>Saves a freshly fetched list for a provider.</summary>
    public void Save(string providerId, IEnumerable<CachedModelOption> models, DateTimeOffset refreshedAtUtc)
    {
        var snapshot = new ModelCatalogSnapshot(refreshedAtUtc, models.ToArray());
        lock (_gate)
        {
            _snapshots[providerId] = snapshot;
            Persist();
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return;
            }

            var stored = JsonSerializer.Deserialize<Dictionary<string, ModelCatalogSnapshot>>(File.ReadAllText(_path), Options);
            if (stored is null)
            {
                return;
            }

            foreach (var pair in stored)
            {
                if (!string.IsNullOrWhiteSpace(pair.Key) && pair.Value is not null)
                {
                    _snapshots[pair.Key] = pair.Value;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // A damaged cache is simply ignored; the next refresh rebuilds it.
            System.Diagnostics.Debug.WriteLine($"Model catalog cache ignored ({ex.GetType().Name}).");
        }
    }

    private void Persist()
    {
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_snapshots, Options));
            File.Move(temp, _path, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The list is still usable in memory when the cache file cannot be written.
            System.Diagnostics.Debug.WriteLine($"Model catalog cache not written ({ex.GetType().Name}).");
        }
    }
}
