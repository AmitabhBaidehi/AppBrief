namespace AppBrief.Core.Providers;

public sealed record ProviderProfile(
    string Id,
    string Kind,
    Uri BaseUrl,
    string ModelId,
    string? ApiKeyEnvVar,
    bool IsCloud,
    string Comment,
    int? NumContext = null,
    int MaxInputTokens = 8000,
    bool Enabled = true,
    string? DisplayName = null,
    int? RequestsPerMinute = null)
{
    public string Name => string.IsNullOrWhiteSpace(DisplayName) ? Id : DisplayName;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(Kind) || !BaseUrl.IsAbsoluteUri ||
            (BaseUrl.Scheme != Uri.UriSchemeHttp && BaseUrl.Scheme != Uri.UriSchemeHttps) ||
            !string.IsNullOrEmpty(BaseUrl.UserInfo) || !string.IsNullOrEmpty(BaseUrl.Query) || !string.IsNullOrEmpty(BaseUrl.Fragment))
        {
            throw new ArgumentException("Provider profile requires an absolute HTTP(S) base URL without embedded credentials or query data.");
        }

        if (MaxInputTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxInputTokens), "Provider input token budget must be positive.");
        }

        if (RequestsPerMinute is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(RequestsPerMinute), "Provider request limit must be positive when set.");
        }

        if (IsCloud && string.IsNullOrWhiteSpace(ApiKeyEnvVar))
        {
            throw new ArgumentException("Cloud provider profiles must name an API key environment variable.");
        }
    }
}

public sealed class ProviderProfileCatalog
{
    public const string DefaultFileName = "appbrief.providers.json";
    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly IReadOnlyDictionary<string, ProviderProfile> _profiles;

    public ProviderProfileCatalog(IEnumerable<ProviderProfile> profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        var dictionary = new Dictionary<string, ProviderProfile>(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in profiles)
        {
            profile.Validate();
            if (string.IsNullOrWhiteSpace(profile.Id) || !dictionary.TryAdd(profile.Id, profile))
            {
                throw new ArgumentException("Provider profile IDs must be non-empty and unique.", nameof(profiles));
            }

        }

        _profiles = dictionary;
    }

    public IReadOnlyCollection<ProviderProfile> Profiles => _profiles.Values.OrderBy(profile => profile.Id, StringComparer.Ordinal).ToArray();

    public ProviderProfile Get(string id) => _profiles.TryGetValue(id, out var profile)
        ? profile
        : throw new KeyNotFoundException($"Provider profile '{id}' was not found.");

    public static ProviderProfileCatalog Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var stream = File.OpenRead(path);
        var profiles = System.Text.Json.JsonSerializer.Deserialize<List<ProviderProfile>>(stream, JsonOptions)
            ?? throw new InvalidDataException("Provider profile file did not contain a profile list.");
        return new ProviderProfileCatalog(profiles);
    }
}
