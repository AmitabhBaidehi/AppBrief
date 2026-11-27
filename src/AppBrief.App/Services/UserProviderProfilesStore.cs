using System.Text.Json;
using System.IO;
using AppBrief.Core.Providers;
using AppBrief.Core.Identity;

namespace AppBrief.App.Services;

/// <summary>Stores user provider profiles and disabled built-in IDs without API key values.</summary>
public sealed class UserProviderProfilesStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private readonly string _path;

    public UserProviderProfilesStore(string? directory = null)
    {
        var root = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ProductIdentity.Instance.Name);
        _path = Path.Combine(root, "providers.user.json");
    }

    public UserProviderSettings Load()
    {
        if (!File.Exists(_path)) return new UserProviderSettings(Array.Empty<ProviderProfile>(), Array.Empty<string>());
        return JsonSerializer.Deserialize<UserProviderSettings>(File.ReadAllText(_path), Options)
            ?? new UserProviderSettings(Array.Empty<ProviderProfile>(), Array.Empty<string>());
    }

    public void Save(UserProviderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        foreach (var profile in settings.Profiles) profile.Validate();
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
        File.Move(temp, _path, true);
    }
}

public sealed record UserProviderSettings(IReadOnlyList<ProviderProfile> Profiles, IReadOnlyList<string> DisabledBuiltInIds, IReadOnlyDictionary<string, string>? ModelTags = null);
