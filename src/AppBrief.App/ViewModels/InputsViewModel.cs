using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Security.Cryptography;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using AppBrief.Contracts.Ai;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.Contracts.Workspace;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Security;
using AppBrief.Core.Workspace;
using AppBrief.Core.Providers;
using ProcessingMode = AppBrief.Contracts.Generation.ProcessingMode;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Database.Connection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>
/// One selectable supplied-document class.
/// </summary>
/// <param name="Value">Class value.</param>
/// <param name="Label">Name shown in the list.</param>
public sealed record SuppliedDocumentTypeOption(SuppliedDocumentType Value, string Label);
public sealed record InputAssetStatusRow(InputAsset Asset, long SizeBytes, string ParseStatus, string Message)
{
    public string Type => Asset.Extension.Length == 0 ? "File" : Asset.Extension.TrimStart('.').ToUpperInvariant();
    public string SizeText => SizeBytes < 1024 ? $"{SizeBytes} bytes" : $"{SizeBytes / 1024.0:N1} KB";
}
public sealed record ProcessingModeOption(ProcessingMode Value, string Label);
public sealed record DataClassificationOption(DataClassification Value, string Label);
public sealed record ProviderModelOption(string Id, string Details, string Display)
{
    public static ProviderModelOption Create(string id, string details) => new(id, details, string.IsNullOrWhiteSpace(details) ? id : $"{id}  ·  {details}");
}

/// <summary>One row of the live model status list: what the provider currently says about a model.</summary>
public sealed record ModelStatusRow(string ModelId, string Status, string Detail, bool CanUse)
{
    /// <summary>Gets a value indicating whether the model can be used right now.</summary>
    public bool IsAvailable => Status == "Available";

    /// <summary>Gets a value indicating whether the model is in a cooldown window.</summary>
    public bool IsCoolingDown => Status == "Cooling down";

    /// <summary>Gets a value indicating whether the model is retired or no longer offered.</summary>
    public bool IsRetired => Status is "Retired" or "Not offered";
}

/// <summary>
/// One supplied-document row (FR-INP-06).
/// </summary>
/// <param name="Entry">Stored document.</param>
/// <param name="SizeText">Human-readable size.</param>
public sealed record SuppliedDocumentItem(SuppliedDocumentEntry Entry, string SizeText)
{
    /// <summary>Gets the original file name.</summary>
    public string FileName => Entry.OriginalFileName;

    /// <summary>Gets the stored class.</summary>
    public SuppliedDocumentType Type => Entry.Type;
}

/// <summary>
/// A finding shown before a run (FR-INP-12, NFR-USA-02).
/// </summary>
/// <param name="Message">What is wrong.</param>
/// <param name="Fix">What to do about it.</param>
/// <param name="IsError">True when the finding blocks the affected input.</param>
public sealed record ValidationIssue(string Message, string Fix, bool IsError)
{
    /// <summary>Gets the plain-English line shown to the user.</summary>
    public string Display => IsError
        ? $"✖ {Message} What to do: {Fix}"
        : $"▲ {Message} What to do: {Fix}";

    /// <summary>Gets the neutral hint shown before the user has taken an action.</summary>
    public string Hint => $"{Message} {Fix}";
}

/// <summary>
/// Inputs screen: project, source code and database (FR-INP-01 to FR-INP-04, FR-INP-11, FR-INP-12).
/// </summary>
public sealed partial class InputsViewModel : ObservableObject, IDisposable
{
    private readonly IWorkspaceService _workspace;
    private readonly IFolderPicker _folderPicker;
    private readonly IUserPreferencesStore _preferences;
    private readonly ICodeInventoryService _inventoryService;
    private readonly SqlConnectionTester _connectionTester;
    private readonly SuppliedDocumentStore _suppliedStore;
    private readonly IFilePicker _filePicker;
    private readonly ISecureSecretStore? _secureSecretStore;
    private readonly UserProviderProfilesStore _userProfilesStore;
    private readonly ModelCatalogStore _modelCatalogStore;
    private readonly ModelHealthStore _modelHealthStore;
    private UserProviderSettings _userProfileSettings = new(Array.Empty<ProviderProfile>(), Array.Empty<string>());
    private readonly HashSet<string> _builtInProfileIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _profileModelTags = new(StringComparer.OrdinalIgnoreCase);
    private string? _loadedCredentialKey;

    private readonly TimeProvider _timeProvider;

    private CancellationTokenSource? _scanCancellation;
    private object? _activeScan;
    private ITimer? _saveTimer;
    private ITimer? _modelRefreshTimer;
    private bool _savePending;
    private readonly Dictionary<string, InputAsset> _latestAssets = new(StringComparer.OrdinalIgnoreCase);
    private bool _loadingAiSettings;
    private ProjectProcessingPolicy _processingPolicy = ProjectProcessingPolicy.Default;

    [ObservableProperty]
    private string _providerProfileId = "ollama";

    [ObservableProperty]
    private string _providerModelTag = string.Empty;

    private readonly HttpClient _aiSettingsHttpClient;
    [ObservableProperty] private string _apiKeyInput = string.Empty;
    [ObservableProperty] private string? _selectedModel;
    public ObservableCollection<string> AvailableModels { get; } = new();
    public ObservableCollection<ProviderModelOption> AvailableModelOptions { get; } = new();
    [ObservableProperty] private bool _providerConnectionSucceeded;
    public bool IsCloudProfile => SelectedProviderProfile?.IsCloud == true;
    public bool IsModelRequired => SelectedProviderProfile is { IsCloud: true } && string.IsNullOrWhiteSpace(ProviderModelTag);
    public bool CanShowConnectionTest => SelectedProviderProfile is { } p && !string.Equals(p.Kind, "mock", StringComparison.OrdinalIgnoreCase);
    public bool CanTestProvider => SelectedProviderProfile is { Enabled: true } p && (!p.IsCloud || CanUseCloud);

    [ObservableProperty]
    private bool _cloudConsentAccepted;

    [ObservableProperty]
    private string _aiSettingsMessage = string.Empty;

    [ObservableProperty]
    private bool _isReplayOnly;

    public ObservableCollection<ProviderProfile> ProviderProfiles { get; } = new();
    public IEnumerable<ProviderProfile> ConnectableProviderProfiles => ProviderProfiles.Where(profile => profile.Enabled && !string.Equals(profile.Kind, "mock", StringComparison.OrdinalIgnoreCase));
    public IEnumerable<ProviderProfile> SelectableProviderProfiles => ProviderProfiles.Where(profile => profile.Enabled);
    public IReadOnlyList<string> ProviderKinds { get; } = new[] { "ollama", "openai-compatible" };
    [ObservableProperty] private ProviderProfile? _selectedSettingsProfile;
    [ObservableProperty] private string _newProfileName = string.Empty;
    [ObservableProperty] private string _newProfileKind = "openai-compatible";
    [ObservableProperty] private string _newProfileEndpoint = string.Empty;
    [ObservableProperty] private string _newProfileModel = string.Empty;
    [ObservableProperty] private string _newProfileEnvironmentVariable = string.Empty;
    [ObservableProperty] private string _newProfileRequestsPerMinute = string.Empty;
    public IReadOnlyList<ProcessingModeOption> ProcessingModes { get; } = new[]
    {
        new ProcessingModeOption(ProcessingMode.LocalOnly, "Local only"), new ProcessingModeOption(ProcessingMode.CloudAllowed, "Cloud allowed")
    };
    public IReadOnlyList<DataClassificationOption> DataClassifications { get; } = new[]
    {
        new DataClassificationOption(DataClassification.Confidential, "Full — complete project facts"), new DataClassificationOption(DataClassification.Synthetic, "Redacted — synthetic facts only")
    };

    [ObservableProperty]
    private ProcessingMode _processingMode = ProcessingMode.LocalOnly;

    [ObservableProperty]
    private DataClassification _dataClassification = DataClassification.Confidential;

    public string ProcessingModeBadge => ProcessingMode == ProcessingMode.CloudAllowed ? "Cloud allowed" : "Local only";
    public string ProcessingBanner => ProcessingMode == ProcessingMode.CloudAllowed
        ? "Cloud is on: only synthetic project data is sent to the providers you enabled."
        : "Everything stays on this computer.";
    public string ProviderBadge => $"{ProviderProfileId} · {(string.IsNullOrWhiteSpace(ProviderModelTag) ? "model not set" : ProviderModelTag)}";
    public string ReplayBadge => IsReplayOnly ? "Replay (cached)" : "Live";
    public string KeyStatus => SelectedProviderProfile is { IsCloud: true } p && _secureSecretStore?.TryGet($"ai/{p.Id}", out _) == true ? "Key saved" : SelectedProviderProfile?.ApiKeyEnvVar is { Length: > 0 } keyName && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(keyName)) ? "Key found (environment)" : "Key not found";
    public ProviderProfile? SelectedProviderProfile => ProviderProfiles.FirstOrDefault(profile => string.Equals(profile.Id, ProviderProfileId, StringComparison.OrdinalIgnoreCase));
    public string CloudGateReason => ProcessingMode != ProcessingMode.CloudAllowed
        ? "Choose Cloud allowed mode to use a cloud provider."
        : !CloudConsentAccepted ? "Give consent to allow cloud processing."
        : "Cloud processing is allowed.";
    public string CloudGateNotice => CanUseCloud ? string.Empty : CloudGateReason;
    public bool CanUseCloud => ProcessingMode == ProcessingMode.CloudAllowed && CloudConsentAccepted;

    partial void OnProcessingModeChanged(ProcessingMode value)
    {
        if (value == ProcessingMode.CloudAllowed && !CloudConsentAccepted && !_loadingAiSettings)
        {
            AiSettingsMessage = "Give consent to allow cloud processing first.";
            ProcessingMode = ProcessingMode.LocalOnly;
            return;
        }
        _processingPolicy = _processingPolicy with { Mode = value };
        OnPropertyChanged(nameof(ProcessingModeBadge)); OnPropertyChanged(nameof(ProcessingBanner)); OnPropertyChanged(nameof(CloudGateReason)); OnPropertyChanged(nameof(CloudGateNotice)); RefreshCloudOptions(); SaveAiSettings();
    }
    partial void OnDataClassificationChanged(DataClassification value)
    {
        _processingPolicy = _processingPolicy with { Classification = value };
        OnPropertyChanged(nameof(CloudGateReason)); OnPropertyChanged(nameof(CloudGateNotice)); RefreshCloudOptions();
        SaveAiSettings();
    }
    partial void OnProviderProfileIdChanged(string value)
    {
        var profile = ProviderProfiles.FirstOrDefault(item => string.Equals(item.Id, value, StringComparison.OrdinalIgnoreCase));
        if (profile is not null)
        {
            ProviderModelTag = _profileModelTags.TryGetValue(profile.Id, out var savedModel) ? savedModel : profile.ModelId;
            SelectedSettingsProfile = profile;
            _loadingAiSettings = true;
            SelectedProviderEndpointUrl = profile.BaseUrl.AbsoluteUri.TrimEnd('/');
            _loadingAiSettings = false;
        }
        LoadCachedModels(profile);
        AiSettingsMessage = string.Empty; ProviderConnectionSucceeded = false;
        ApiKeyInput = profile is { IsCloud: true } && _secureSecretStore?.TryGet($"ai/{profile.Id}", out var savedKey) == true && !string.IsNullOrWhiteSpace(savedKey)
            ? savedKey
            : string.Empty;
        OnPropertyChanged(nameof(SelectedProviderProfile)); OnPropertyChanged(nameof(KeyStatus)); OnPropertyChanged(nameof(IsCloudProfile)); OnPropertyChanged(nameof(IsModelRequired)); OnPropertyChanged(nameof(CanTestProvider)); OnPropertyChanged(nameof(CanShowConnectionTest)); OnPropertyChanged(nameof(ProviderBadge)); OnPropertyChanged(nameof(FailoverChainText)); SaveAiSettings();
    }

    [ObservableProperty]
    private string _selectedProviderEndpointUrl = string.Empty;

    partial void OnSelectedProviderEndpointUrlChanged(string value)
    {
        if (_loadingAiSettings || string.IsNullOrWhiteSpace(value)) return;
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return;
        }

        var idx = FindProfileIndex(ProviderProfileId);
        if (idx >= 0 && !Uri.Equals(ProviderProfiles[idx].BaseUrl, uri))
        {
            ProviderProfiles[idx] = ProviderProfiles[idx] with { BaseUrl = uri };
            SelectedSettingsProfile = ProviderProfiles[idx];
            SaveUserProviderProfiles();
            OnPropertyChanged(nameof(SelectedProviderProfile));
        }
    }
    partial void OnProviderModelTagChanged(string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            var sepIndex = value.IndexOf("  ·  ", StringComparison.Ordinal);
            if (sepIndex > 0)
            {
                ProviderModelTag = value[..sepIndex].Trim();
                return;
            }
        }

        var normalized = ModelCatalogRules.NormalizeModelId(ProviderProfileId, value);
        if (!string.Equals(normalized, value, StringComparison.Ordinal))
        {
            ProviderModelTag = normalized;
            return;
        }

        OnPropertyChanged(nameof(ProviderBadge)); OnPropertyChanged(nameof(IsModelRequired)); OnPropertyChanged(nameof(FailoverChainText)); RefreshValidation(); SaveAiSettings();
        if (!_loadingAiSettings && !string.IsNullOrWhiteSpace(ProviderProfileId))
        {
            _profileModelTags[ProviderProfileId] = value;
            SaveUserProviderProfiles();
        }
    }
    partial void OnIsReplayOnlyChanged(bool value) { OnPropertyChanged(nameof(ReplayBadge)); SaveAiSettings(); }
    partial void OnCloudConsentAcceptedChanged(bool value)
    {
        if (_loadingAiSettings) return;
        if (value)
        {
            _processingPolicy = _processingPolicy.GrantCloudAccess(_timeProvider, "Cloud processing is permitted for Synthetic project data.");
            ProcessingMode = ProcessingMode.CloudAllowed;
        }
        else
        {
            _processingPolicy = _processingPolicy with { CloudConsentRecordedAtUtc = null, CloudDisclosureText = null };
            if (ProcessingMode == ProcessingMode.CloudAllowed) ProcessingMode = ProcessingMode.LocalOnly;
        }
        OnPropertyChanged(nameof(CloudGateReason)); OnPropertyChanged(nameof(CloudGateNotice));
        RefreshCloudOptions();
        SaveAiSettings();
    }

    public void SelectProviderProfile(ProviderProfile? profile)
    {
        if (profile is null) return;
        if (profile.IsCloud && (ProcessingMode != ProcessingMode.CloudAllowed || !CloudConsentAccepted))
        {
            AiSettingsMessage = CloudGateReason;
            return;
        }
        ProviderProfileId = profile.Id;
        ProviderModelTag = profile.ModelId;
        AiSettingsMessage = string.Empty;
    }

    [RelayCommand]
    private void AddProviderProfile()
    {
        var name = NewProfileName.Trim();
        var editing = SelectedSettingsProfile is { } selected && !_builtInProfileIds.Contains(selected.Id);
        var id = editing ? SelectedSettingsProfile!.Id : new string(name.ToUpperInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        var cloud = !NewProfileKind.Equals("ollama", StringComparison.OrdinalIgnoreCase);
        var endpoint = Uri.TryCreate(NewProfileEndpoint.Trim(), UriKind.Absolute, out var uri) ? uri : null;
        var rpm = string.IsNullOrWhiteSpace(NewProfileRequestsPerMinute) ? (int?)null
            : int.TryParse(NewProfileRequestsPerMinute, out var parsedRpm) && parsedRpm > 0 ? parsedRpm : -1;
        if (name.Length == 0 || endpoint is null || ProviderProfiles.Any(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase) && (!editing || !ReferenceEquals(p, SelectedSettingsProfile))) ||
            (cloud && endpoint.Scheme != Uri.UriSchemeHttps) || string.IsNullOrWhiteSpace(NewProfileModel) ||
            (cloud && string.IsNullOrWhiteSpace(NewProfileEnvironmentVariable)) || rpm == -1)
        {
            AiSettingsMessage = "Enter a unique name, valid endpoint, model, and environment variable. Cloud addresses must use HTTPS.";
            return;
        }
        var profile = new ProviderProfile(id, cloud ? "openai-compatible" : "ollama", endpoint, NewProfileModel.Trim(), cloud ? NewProfileEnvironmentVariable.Trim() : null, cloud, "User profile", Enabled: SelectedSettingsProfile?.Enabled ?? true, DisplayName: name, RequestsPerMinute: rpm);
        try
        {
            profile.Validate();
            if (editing) { var index = FindProfileIndex(id); ProviderProfiles[index] = profile; } else ProviderProfiles.Add(profile);
            SelectedSettingsProfile = profile; SaveUserProviderProfiles();
            if (!editing)
            {
                SelectedSettingsProfile = null;
                NewProfileName = NewProfileEndpoint = NewProfileModel = NewProfileEnvironmentVariable = string.Empty;
                NewProfileRequestsPerMinute = string.Empty;
            }
            AiSettingsMessage = editing ? "Provider saved" : "Provider added";
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            AiSettingsMessage = "Provider settings could not be saved.";
        }
    }

    [RelayCommand]
    private void RemoveProviderProfile()
    {
        var profile = SelectedSettingsProfile;
        if (profile is null) return;
        if (_builtInProfileIds.Contains(profile.Id)) { AiSettingsMessage = "Built-in providers can be disabled, but not removed."; return; }
        try { _secureSecretStore?.Remove($"ai/{profile.Id}"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
        {
            AiSettingsMessage = "The saved key could not be removed.";
            return;
        }
        ProviderProfiles.Remove(profile); SelectedSettingsProfile = null; SaveUserProviderProfiles();
        if (ProviderProfileId.Equals(profile.Id, StringComparison.OrdinalIgnoreCase)) ProviderProfileId = "ollama";
        AiSettingsMessage = "Provider removed";
    }

    [RelayCommand]
    private void ToggleProviderProfile()
    {
        var profile = SelectedSettingsProfile;
        if (profile is null) return;
        var updated = profile with { Enabled = !profile.Enabled };
        var index = FindProfileIndex(profile.Id); if (index >= 0) ProviderProfiles[index] = updated;
        SelectedSettingsProfile = updated; SaveUserProviderProfiles();
        AiSettingsMessage = updated.Enabled ? "Provider enabled" : "Provider disabled";
    }

    private int FindProfileIndex(string id) => Enumerable.Range(0, ProviderProfiles.Count)
        .FirstOrDefault(i => ProviderProfiles[i].Id.Equals(id, StringComparison.OrdinalIgnoreCase), -1);

    private void SaveUserProviderProfiles()
    {
        _userProfileSettings = new UserProviderSettings(
            ProviderProfiles.Where(p => !_builtInProfileIds.Contains(p.Id)).ToArray(),
            ProviderProfiles.Where(p => _builtInProfileIds.Contains(p.Id) && !p.Enabled).Select(p => p.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            new Dictionary<string, string>(_profileModelTags, StringComparer.OrdinalIgnoreCase));
        _userProfilesStore.Save(_userProfileSettings);
        OnPropertyChanged(nameof(SelectableProviderProfiles));
        OnPropertyChanged(nameof(FailoverChainText));
    }

    partial void OnSelectedSettingsProfileChanged(ProviderProfile? value)
    {
        if (value is null) return;
        if (!string.Equals(ProviderProfileId, value.Id, StringComparison.OrdinalIgnoreCase))
        {
            ProviderProfileId = value.Id;
            return;
        }
        NewProfileName = value.DisplayName ?? value.Id;
        NewProfileKind = value.Kind;
        NewProfileEndpoint = value.BaseUrl.AbsoluteUri.TrimEnd('/');
        NewProfileModel = value.ModelId;
        NewProfileEnvironmentVariable = value.ApiKeyEnvVar ?? string.Empty;
        NewProfileRequestsPerMinute = value.RequestsPerMinute?.ToString() ?? string.Empty;
    }

    [RelayCommand]
    private void SaveSettings()
    {
        try
        {
            SaveUserProviderProfiles();
            FlushAutoSave();
            AiSettingsMessage = "Settings saved";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            AiSettingsMessage = "Settings could not be saved.";
        }
    }

    [RelayCommand]
    private void SaveApiKey()
    {
        if (SelectedProviderProfile is not { IsCloud: true } profile || _secureSecretStore is null || string.IsNullOrWhiteSpace(ApiKeyInput)) return;
        try
        {
            _secureSecretStore.Save($"ai/{profile.Id}", ApiKeyInput);
            ApiKeyInput = string.Empty;
            AiSettingsMessage = "Key saved";
            OnPropertyChanged(nameof(KeyStatus));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
        {
            ApiKeyInput = string.Empty;
            AiSettingsMessage = "The key could not be saved.";
        }
    }

    [RelayCommand]
    private void RemoveApiKey()
    {
        if (SelectedProviderProfile is not { IsCloud: true } profile || _secureSecretStore is null) return;
        try { _secureSecretStore.Remove($"ai/{profile.Id}"); AiSettingsMessage = string.Empty; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException) { AiSettingsMessage = "The key could not be removed."; }
        OnPropertyChanged(nameof(KeyStatus));
    }

    [RelayCommand]
    private async Task TestProviderConnectionAsync(CancellationToken cancellationToken)
    {
        var profile = SelectedProviderProfile;
        ProviderConnectionSucceeded = false;
        if (profile is null || !CanTestProvider) { AiSettingsMessage = profile?.IsCloud == true ? CloudGateReason : "Choose an enabled provider first."; return; }
        var enteredKey = ApiKeyInput?.Trim();
        var key = !string.IsNullOrWhiteSpace(enteredKey) ? enteredKey : _secureSecretStore?.TryGet($"ai/{profile.Id}", out var saved) == true && !string.IsNullOrWhiteSpace(saved)
            ? saved.Trim() : string.IsNullOrWhiteSpace(profile.ApiKeyEnvVar) ? null : Environment.GetEnvironmentVariable(profile.ApiKeyEnvVar)?.Trim();
        if (profile.IsCloud && string.IsNullOrWhiteSpace(key)) { AiSettingsMessage = "Enter an API key."; return; }
        var isOllama = profile.Kind.Equals("ollama", StringComparison.OrdinalIgnoreCase)
            || profile.Id.Equals("ollama", StringComparison.OrdinalIgnoreCase);
        var baseUriText = profile.BaseUrl.AbsoluteUri.TrimEnd('/');
        if (isOllama && baseUriText.EndsWith("/v1", StringComparison.OrdinalIgnoreCase))
        {
            baseUriText = baseUriText[..^3];
        }
        var requestUrl = baseUriText + (isOllama ? "/api/tags" : "/models");
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(requestUrl));
        request.Headers.UserAgent.ParseAdd("AppBrief/1.0");
        if (profile.IsCloud) request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
        try
        {
            using var response = await _aiSettingsHttpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden) { AiSettingsMessage = "Key rejected"; return; }
            if (response.StatusCode == HttpStatusCode.NotFound && !isOllama) { AiSettingsMessage = "Address not found"; return; }
            if (response.StatusCode == HttpStatusCode.TooManyRequests) { AiSettingsMessage = "Limit reached (HTTP 429)"; return; }
            if (!response.IsSuccessStatusCode && !(isOllama && response.StatusCode == HttpStatusCode.NotFound))
            {
                AiSettingsMessage = $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase ?? response.StatusCode.ToString()})";
                return;
            }

            ProviderModelOption[] models = Array.Empty<ProviderModelOption>();
            if (response.IsSuccessStatusCode)
            {
                using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
                var listName = isOllama ? "models" : "data";
                var property = isOllama ? "name" : "id";
                models = doc.RootElement.TryGetProperty(listName, out var array) && array.ValueKind == JsonValueKind.Array
                    ? array.EnumerateArray().Select(item => ReadModel(item, property, isOllama ? "ollama" : profile.Kind)).Where(model => model is not null).Cast<ProviderModelOption>().DistinctBy(model => model.Id, StringComparer.Ordinal).ToArray()
                    : Array.Empty<ProviderModelOption>();
            }

            if (isOllama && models.Length == 0)
            {
                using var fallbackReq = new HttpRequestMessage(HttpMethod.Get, new Uri(baseUriText + "/v1/models"));
                fallbackReq.Headers.UserAgent.ParseAdd("AppBrief/1.0");
                using var fallbackRes = await _aiSettingsHttpClient.SendAsync(fallbackReq, cancellationToken);
                if (fallbackRes.IsSuccessStatusCode)
                {
                    using var doc = await JsonDocument.ParseAsync(await fallbackRes.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
                    models = doc.RootElement.TryGetProperty("data", out var array) && array.ValueKind == JsonValueKind.Array
                        ? array.EnumerateArray().Select(item => ReadModel(item, "id", "openai-compatible")).Where(model => model is not null).Cast<ProviderModelOption>().DistinctBy(model => model.Id, StringComparer.Ordinal).ToArray()
                        : Array.Empty<ProviderModelOption>();
                }
                else if (!response.IsSuccessStatusCode)
                {
                    AiSettingsMessage = "Address not found";
                    return;
                }
            }
            ApplyModelCatalog(profile, models);
            if (models.Length > 0)
            {
                _modelCatalogStore.Save(
                    profile.Id,
                    models.Select(model => new CachedModelOption(model.Id, model.Details)),
                    _timeProvider.GetUtcNow());
                OnPropertyChanged(nameof(ModelsUpdatedText));
            }
            if (!string.IsNullOrWhiteSpace(enteredKey) && profile.IsCloud && _secureSecretStore is not null)
            {
                try
                {
                    _secureSecretStore.Save($"ai/{profile.Id}", enteredKey);
                    ApiKeyInput = string.Empty;
                    OnPropertyChanged(nameof(KeyStatus));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
                {
                    ProviderConnectionSucceeded = true;
                    AiSettingsMessage = "Connected, but the key could not be saved securely.";
                    return;
                }
            }
            if (string.IsNullOrWhiteSpace(ProviderModelTag) && AvailableModels.Count > 0) ProviderModelTag = AvailableModels[0];
            ProviderConnectionSucceeded = true;
            AiSettingsMessage = $"Connected ({AvailableModels.Count} models)";
        }
        catch (HttpRequestException ex) { AiSettingsMessage = $"Network error: {ex.InnerException?.Message ?? ex.Message}"; }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested) { AiSettingsMessage = "Request timed out"; }
        catch (JsonException) { AiSettingsMessage = "Invalid JSON response"; }
    }

    private static ProviderModelOption? ReadModel(JsonElement item, string property, string kind)
    {
        if (!item.TryGetProperty(property, out var idElement) || idElement.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(idElement.GetString())) return null;
        var id = idElement.GetString()!;
        if (kind.Equals("ollama", StringComparison.OrdinalIgnoreCase))
        {
            var details = item.TryGetProperty("details", out var d) && d.ValueKind == JsonValueKind.Object
                ? string.Join(" · ", new[] { GetString(d, "family"), GetString(d, "parameter_size"), GetString(d, "quantization_level") }.Where(s => !string.IsNullOrWhiteSpace(s)))
                : string.Empty;
            if (item.TryGetProperty("size", out var size) && size.TryGetInt64(out var bytes)) details = string.Join(" · ", new[] { details, $"{bytes / 1_000_000_000d:0.#} GB" }.Where(s => s.Length > 0));
            return ProviderModelOption.Create(id, details);
        }
        var owner = GetString(item, "owned_by");
        var context = item.TryGetProperty("context_length", out var contextElement) && contextElement.TryGetInt32(out var contextValue) ? $"context {contextValue:N0}" : string.Empty;
        return ProviderModelOption.Create(id, string.Join(" · ", new[] { owner, context }.Where(s => !string.IsNullOrWhiteSpace(s))));
    }

    /// <summary>Gets the saved API key for the selected cloud provider, if one is stored securely.</summary>
    public bool TryGetSavedApiKey(out string savedKey)
    {
        if (SelectedProviderProfile is { IsCloud: true } profile &&
            _secureSecretStore?.TryGet($"ai/{profile.Id}", out var key) == true &&
            !string.IsNullOrWhiteSpace(key))
        {
            savedKey = key;
            return true;
        }

        savedKey = string.Empty;
        return false;
    }

    private static string? GetString(JsonElement item, string property) => item.TryGetProperty(property, out var element) && element.ValueKind == JsonValueKind.String ? element.GetString() : null;

    private void ApplyModelCatalog(ProviderProfile profile, IEnumerable<ProviderModelOption> models)
    {
        AvailableModels.Clear();
        AvailableModelOptions.Clear();

        // Normalize and drop non-chat endpoints before anything is shown, cached or saved: Gemini
        // lists ids as "models/..." and mixes in image, speech, research and agent models.
        var chatModels = models
            .Where(model => !string.IsNullOrWhiteSpace(model.Id))
            .Select(model => ProviderModelOption.Create(ModelCatalogRules.NormalizeModelId(profile.Id, model.Id), model.Details))
            .DistinctBy(model => model.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var model in DecorateAndOrderModels(profile, chatModels))
        {
            AvailableModels.Add(model.Id);
            AvailableModelOptions.Add(model);
        }

        // A junk model chosen before this filter existed must not stay selected and be sent to the provider.
        var currentTag = ModelCatalogRules.NormalizeModelId(profile.Id, ProviderModelTag);
        if (currentTag.Length > 0
            && AvailableModels.Count > 0
            && !AvailableModels.Contains(currentTag, StringComparer.OrdinalIgnoreCase)
            && (ModelCatalogRules.IsUtilityModel(currentTag) || ModelCatalogRules.IsKnownRetired(profile.Id, currentTag)))
        {
            ProviderModelTag = AvailableModels[0];
        }

        OnPropertyChanged(nameof(ModelsUpdatedText));
    }

    private void LoadCachedModels(ProviderProfile? profile)
    {
        ModelStatusRows.Clear();
        HasModelStatus = false;
        ModelStatusSummary = string.Empty;
        if (profile is null)
        {
            AvailableModels.Clear();
            AvailableModelOptions.Clear();
            return;
        }

        var snapshot = _modelCatalogStore.Load(profile.Id);
        ApplyModelCatalog(
            profile,
            snapshot?.Models.Select(model => ProviderModelOption.Create(model.Id, model.Details)) ?? Enumerable.Empty<ProviderModelOption>());
    }

    private static IReadOnlyList<ProviderModelOption> DecorateAndOrderModels(ProviderProfile profile, IEnumerable<ProviderModelOption> models)
    {
        var availability = ModelCatalogRules.AvailabilityLabel(profile.Id, !profile.IsCloud);
        return models
            .Where(model => !ModelCatalogRules.IsUtilityModel(model.Id))
            .Where(model => !ModelCatalogRules.IsKnownRetired(profile.Id, model.Id))
            .Where(model => ModelCatalogRules.IsFreeModel(profile.Id, model.Id))
            .Select(model =>
            {
                var details = string.IsNullOrWhiteSpace(model.Details) ? availability : $"{availability} · {model.Details}";
                return ProviderModelOption.Create(model.Id, details);
            })
            .OrderBy(model => model.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>Fetches the provider's current model list on demand.</summary>
    [RelayCommand]
    private async Task RefreshModelsAsync(CancellationToken cancellationToken)
    {
        if (!CanTestProvider)
        {
            if (SelectedProviderProfile?.IsCloud == true)
            {
                AiSettingsMessage = CloudGateReason;
            }
            return;
        }

        await TestProviderConnectionAsync(cancellationToken);
        OnPropertyChanged(nameof(ModelsUpdatedText));
        if (HasModelStatus && SelectedProviderProfile is { } profile)
        {
            BuildModelStatus(profile);
        }
    }

    private void RefreshModelsIfStale()
    {
        var profile = SelectedProviderProfile;
        if (profile is null || !CanTestProvider)
        {
            return;
        }

        if (_modelCatalogStore.IsStale(profile.Id, _timeProvider.GetUtcNow()))
        {
            _ = TestProviderConnectionAsync(CancellationToken.None);
        }
    }

    private void OnModelRefreshTimer()
    {
        var app = System.Windows.Application.Current;
        if (app is null)
        {
            RefreshModelsIfStale();
            return;
        }

        app.Dispatcher.InvokeAsync(RefreshModelsIfStale);
    }

    /// <summary>Gets the line that says when the shown model list was fetched from the provider.</summary>
    public string ModelsUpdatedText
    {
        get
        {
            var snapshot = SelectedProviderProfile is { } profile ? _modelCatalogStore.Load(profile.Id) : null;
            return snapshot is null
                ? "No live model list yet. Refresh to load the models this key can actually use."
                : $"Model list from the provider at {snapshot.RefreshedAtUtc.ToLocalTime():HH:mm} · {AvailableModelOptions.Count} usable chat models · refreshes every hour.";
        }
    }

    /// <summary>
    /// Gets the provider/model order a run falls back to when the selected model fails, using the
    /// same plan as the run itself.
    /// </summary>
    public string FailoverChainText
    {
        get
        {
            var profile = SelectedProviderProfile;
            if (profile is null)
            {
                return string.Empty;
            }

            var primaryModel = ModelCatalogRules.NormalizeModelId(
                profile.Id,
                string.IsNullOrWhiteSpace(ProviderModelTag) ? profile.ModelId : ProviderModelTag);
            var chain = new List<string> { $"{profile.Id} · {(primaryModel.Length == 0 ? "default model" : primaryModel)}" };
            var disabledBuiltIns = ProviderProfiles
                .Where(item => _builtInProfileIds.Contains(item.Id) && !item.Enabled)
                .Select(item => item.Id)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var alternative in ProviderFailoverPlan.Order(profile, ProviderProfiles, disabledBuiltIns, _profileModelTags))
            {
                if (alternative.IsCloud && (!CanUseCloud || !HasProviderKey(alternative.Id)))
                {
                    continue;
                }

                chain.Add($"{alternative.Id} · {alternative.ModelId}");
            }

            return chain.Count == 1
                ? "Failover: none. If this model fails, the run stops and reports the provider error."
                : $"Failover order: {string.Join(" → ", chain)}";
        }
    }

    private bool HasProviderKey(string providerId)
    {
        if (_secureSecretStore?.TryGet($"ai/{providerId}", out var saved) == true && !string.IsNullOrWhiteSpace(saved))
        {
            return true;
        }

        var envVar = ProviderProfiles
            .FirstOrDefault(item => item.Id.Equals(providerId, StringComparison.OrdinalIgnoreCase))?.ApiKeyEnvVar;
        return string.IsNullOrWhiteSpace(envVar) || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(envVar));
    }

    [ObservableProperty] private bool _isCheckingModelStatus;
    [ObservableProperty] private bool _hasModelStatus;
    [ObservableProperty] private string _modelStatusSummary = string.Empty;

    /// <summary>Gets the per-model availability, cooldown and retirement status.</summary>
    public ObservableCollection<ModelStatusRow> ModelStatusRows { get; } = new();

    /// <summary>Refreshes the provider's model list and shows the real status of every model it knows.</summary>
    [RelayCommand]
    private async Task CheckModelStatusAsync(CancellationToken cancellationToken)
    {
        if (IsCheckingModelStatus)
        {
            return;
        }

        var profile = SelectedProviderProfile;
        if (profile is null)
        {
            return;
        }

        IsCheckingModelStatus = true;
        try
        {
            if (CanTestProvider)
            {
                await TestProviderConnectionAsync(cancellationToken);
            }
            else if (profile.IsCloud)
            {
                ModelStatusSummary = CloudGateReason;
                return;
            }

            BuildModelStatus(profile);
        }
        finally
        {
            IsCheckingModelStatus = false;
        }
    }

    /// <summary>Selects a model shown in the status list.</summary>
    [RelayCommand]
    private void UseModel(string? modelId)
    {
        if (!string.IsNullOrWhiteSpace(modelId))
        {
            ProviderModelTag = modelId;
        }
    }

    private void BuildModelStatus(ProviderProfile profile)
    {
        ModelStatusRows.Clear();
        var now = _timeProvider.GetUtcNow();
        var live = AvailableModelOptions.Select(model => model.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var health = new Dictionary<string, ModelHealthEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in _modelHealthStore.Snapshot(profile.Id))
        {
            var id = ModelCatalogRules.NormalizeModelId(profile.Id, entry.ModelTag);
            if (id.Length > 0 && !ModelCatalogRules.IsUtilityModel(id))
            {
                health[id] = entry;
            }
        }

        var selected = ModelCatalogRules.NormalizeModelId(profile.Id, ProviderModelTag);
        var known = live
            .Concat(health.Keys)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (selected.Length > 0 && !known.Contains(selected, StringComparer.OrdinalIgnoreCase))
        {
            known.Add(selected);
        }

        var availability = ModelCatalogRules.AvailabilityLabel(profile.Id, !profile.IsCloud);
        var ordered = new List<(int Order, ModelStatusRow Row)>();
        foreach (var id in known)
        {
            health.TryGetValue(id, out var entry);
            var lastError = entry is { LastErrorCode.Length: > 0 } && entry.LastFailureUtc is { } failedAt
                ? $"last error {entry.LastErrorCode} at {failedAt.ToLocalTime():HH:mm}"
                : null;
            if (entry?.CooldownUntilUtc is { } until && until > now)
            {
                ordered.Add((1, new ModelStatusRow(id, "Cooling down", $"{entry.LastErrorCode ?? "error"} · usable in {DescribeRemaining(until - now)}", true)));
                continue;
            }

            if (!live.Contains(id))
            {
                // A model that just worked stays usable even if a stale failure entry says otherwise;
                // only an id the provider has stopped listing is called retired.
                var removed = entry?.Retired == true || ModelCatalogRules.IsKnownRetired(profile.Id, id);
                var reason = lastError is null
                    ? "It is not in the provider's current model list."
                    : $"The provider no longer offers it ({lastError}).";
                ordered.Add(removed
                    ? (3, new ModelStatusRow(id, "Retired", reason, false))
                    : (2, new ModelStatusRow(id, "Not offered", reason, false)));
                continue;
            }

            var detail = $"{availability} · listed by the provider";
            if (lastError is not null)
            {
                detail += $" · {lastError}";
            }

            if (entry?.LastSuccessUtc is { } succeededAt)
            {
                detail += $" · last success {succeededAt.ToLocalTime():HH:mm}";
            }

            ordered.Add((0, new ModelStatusRow(id, "Available", detail, true)));
        }

        foreach (var item in ordered.OrderBy(item => item.Order).ThenBy(item => item.Row.ModelId, StringComparer.OrdinalIgnoreCase))
        {
            ModelStatusRows.Add(item.Row);
        }

        HasModelStatus = ModelStatusRows.Count > 0;
        var available = ModelStatusRows.Count(row => row.IsAvailable);
        var cooling = ModelStatusRows.Count(row => row.IsCoolingDown);
        var retired = ModelStatusRows.Count(row => row.IsRetired);
        ModelStatusSummary = ModelStatusRows.Count == 0
            ? "No models were reported by this provider."
            : $"{available} available · {cooling} cooling down · {retired} retired or not offered";
    }

    private static string DescribeRemaining(TimeSpan remaining) => remaining.TotalMinutes >= 1
        ? $"{(int)remaining.TotalMinutes}m {remaining.Seconds}s"
        : $"{Math.Max(1, Math.Ceiling(remaining.TotalSeconds))}s";

    partial void OnSelectedModelChanged(string? value) { if (!string.IsNullOrWhiteSpace(value)) ProviderModelTag = value; }
    partial void OnApiKeyInputChanged(string value) { if (value.Length == 0) OnPropertyChanged(nameof(ApiKeyInput)); }

    private void RefreshCloudOptions()
    {
        OnPropertyChanged(nameof(CanUseCloud));
        OnPropertyChanged(nameof(CloudGateNotice));
        OnPropertyChanged(nameof(CanTestProvider));
        OnPropertyChanged(nameof(CanShowConnectionTest));
        OnPropertyChanged(nameof(SelectableProviderProfiles));
        OnPropertyChanged(nameof(FailoverChainText));
    }

    public void LoadProviderModels()
    {
        var profile = SelectedProviderProfile;
        if (profile is null)
        {
            return;
        }

        if (profile.IsCloud && !CanTestProvider)
        {
            AiSettingsMessage = CloudGateReason;
            return;
        }

        LoadCachedModels(profile);
        if (AvailableModelOptions.Count == 0 && CanTestProvider)
        {
            _ = TestProviderConnectionAsync(CancellationToken.None);
        }
        else
        {
            RefreshModelsIfStale();
        }
    }

    [ObservableProperty]
    private string _projectName = string.Empty;

    [ObservableProperty]
    private string _clientLabel = string.Empty;

    [ObservableProperty]
    private string _workspaceFolder = string.Empty;

    [ObservableProperty]
    private string _projectStatusText = "No project yet. Creating one keeps every result in the folder you choose.";

    [ObservableProperty]
    private string _autoSaveText = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddSuppliedDocumentsCommand))]
    private bool _hasProject;

    [ObservableProperty]
    private string _sourceRoot = string.Empty;

    [ObservableProperty]
    private string _scanStatusText = "Choose a source folder to see how much code there is.";

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private int _projectsCount;

    [ObservableProperty]
    private int _filesCount;

    [ObservableProperty]
    private int _linesOfCode;

    [ObservableProperty]
    private string _targetFrameworks = "—";

    [ObservableProperty]
    private bool _hasScanResults;

    [ObservableProperty]
    private string _server = string.Empty;

    [ObservableProperty]
    private string _userName = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _trustServerCertificate;

    [ObservableProperty]
    private string _connectionStatusText = "Windows authentication is used by default.";

    [ObservableProperty]
    private bool _connectionFailed;

    [ObservableProperty]
    private bool _isTestingConnection;

    [ObservableProperty]
    private bool _connectionSucceeded;

    [ObservableProperty]
    private string? _selectedDatabase;

    [ObservableProperty]
    private SqlAuthMode _authMode = SqlAuthMode.Windows;

    [ObservableProperty]
    private string _suppliedStatusText = "Files are saved with the project. Reading them comes in a later release.";

    /// <summary>
    /// Initializes the Inputs view model.
    /// </summary>
    /// <param name="workspace">Workspace service.</param>
    /// <param name="folderPicker">Folder picker.</param>
    /// <param name="preferences">Recent location store.</param>
    /// <param name="inventoryService">Source inventory scanner.</param>
    /// <param name="connectionTester">SQL connection tester.</param>
    /// <param name="timeProvider">Time provider driving the auto-save delay.</param>
    /// <param name="secureSecretStore">Encrypted current-user credential store.</param>
    public InputsViewModel(
        IWorkspaceService workspace,
        IFolderPicker folderPicker,
        IUserPreferencesStore preferences,
        ICodeInventoryService inventoryService,
        SqlConnectionTester connectionTester,
        TimeProvider? timeProvider = null,
        SuppliedDocumentStore? suppliedDocumentStore = null,
        IFilePicker? filePicker = null,
        ISecureSecretStore? secureSecretStore = null,
        HttpClient? aiSettingsHttpClient = null,
        UserProviderProfilesStore? userProviderProfilesStore = null,
        ModelCatalogStore? modelCatalogStore = null,
        ModelHealthStore? modelHealthStore = null)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _folderPicker = folderPicker ?? throw new ArgumentNullException(nameof(folderPicker));
        _preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
        _inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
        _connectionTester = connectionTester ?? throw new ArgumentNullException(nameof(connectionTester));
        _timeProvider = timeProvider ?? TimeProvider.System;
        _suppliedStore = suppliedDocumentStore ?? new SuppliedDocumentStore();
        _filePicker = filePicker ?? new NoFilePicker();
        _secureSecretStore = secureSecretStore;
        _aiSettingsHttpClient = aiSettingsHttpClient ?? new HttpClient();
        _userProfilesStore = userProviderProfilesStore ?? new UserProviderProfilesStore();
        _modelCatalogStore = modelCatalogStore ?? new ModelCatalogStore();
        _modelHealthStore = modelHealthStore ?? new ModelHealthStore();

        var providerPath = Path.Combine(AppContext.BaseDirectory, ProviderProfileCatalog.DefaultFileName);
        if (File.Exists(providerPath))
        {
            foreach (var profile in ProviderProfileCatalog.Load(providerPath).Profiles) { ProviderProfiles.Add(profile); _builtInProfileIds.Add(profile.Id); }
        }
        _userProfileSettings = _userProfilesStore.Load();
        if (_userProfileSettings.ModelTags is not null)
            foreach (var pair in _userProfileSettings.ModelTags) _profileModelTags[pair.Key] = pair.Value;
        foreach (var id in _userProfileSettings.DisabledBuiltInIds)
        {
            var index = FindProfileIndex(id);
            if (index >= 0) ProviderProfiles[index] = ProviderProfiles[index] with { Enabled = false };
        }
        foreach (var profile in _userProfileSettings.Profiles)
        {
            var index = FindProfileIndex(profile.Id);
            if (index >= 0) ProviderProfiles[index] = profile;
            else ProviderProfiles.Add(profile);
        }

        var stored = preferences.Load();
        foreach (var item in stored.RecentWorkspaces)
        {
            RecentProjectFolders.Add(item);
        }

        foreach (var item in stored.RecentSourceFolders)
        {
            RecentSourceFolders.Add(item);
        }

        foreach (var item in stored.RecentServers)
        {
            RecentServers.Add(item);
        }

        _loadingAiSettings = true;
        CloudConsentAccepted = stored.LastCloudConsentAccepted;
        if (Enum.TryParse<DataClassification>(stored.LastDataClassification, ignoreCase: true, out var savedClassification))
        {
            DataClassification = savedClassification;
        }

        if (Enum.TryParse<ProcessingMode>(stored.LastProcessingMode, ignoreCase: true, out var savedProcessingMode))
        {
            ProcessingMode = savedProcessingMode;
        }

        if (CloudConsentAccepted)
        {
            _processingPolicy = _processingPolicy.GrantCloudAccess(_timeProvider, "Cloud processing is permitted for Synthetic project data.")
                with { Mode = ProcessingMode, Classification = DataClassification };
        }
        else
        {
            _processingPolicy = _processingPolicy with { Mode = ProcessingMode, Classification = DataClassification };
        }

        if (!string.IsNullOrWhiteSpace(stored.LastProviderProfileId) &&
            FindProfileIndex(stored.LastProviderProfileId) >= 0)
        {
            ProviderProfileId = stored.LastProviderProfileId;
        }

        if (!string.IsNullOrWhiteSpace(stored.LastProviderModelTag))
        {
            ProviderModelTag = stored.LastProviderModelTag;
        }

        IsReplayOnly = stored.LastIsReplayOnly;
        if (SelectedProviderProfile is { IsCloud: true } restoredCloud &&
            _secureSecretStore?.TryGet($"ai/{restoredCloud.Id}", out var restoredKey) == true &&
            !string.IsNullOrWhiteSpace(restoredKey))
        {
            ApiKeyInput = restoredKey;
        }
        if (AvailableModelOptions.Count == 0)
        {
            LoadCachedModels(SelectedProviderProfile);
        }
        _loadingAiSettings = false;
        RefreshCloudOptions();
        _modelRefreshTimer = _timeProvider.CreateTimer(
            _ => OnModelRefreshTimer(),
            null,
            ModelCatalogStore.RefreshInterval,
            ModelCatalogStore.RefreshInterval);

        RecentProjectFolders.CollectionChanged += OnRecentProjectFolderChanged;
        RecentSourceFolders.CollectionChanged += OnRecentSourceChanged;
        RecentServers.CollectionChanged += OnRecentServersChanged;

        RefreshValidation();
    }

    /// <summary>Raised when the user asks to move on to the analysis plan.</summary>
    public event EventHandler? ContinueRequested;

    /// <summary>Gets the recently used project folders.</summary>
    public ObservableCollection<string> RecentProjectFolders { get; } = new();

    /// <summary>Gets the recently used source folders.</summary>
    public ObservableCollection<string> RecentSourceFolders { get; } = new();

    /// <summary>Gets the recently used SQL Server names.</summary>
    public ObservableCollection<string> RecentServers { get; } = new();
    public ObservableCollection<InputAssetStatusRow> InputFiles { get; } = new();

    /// <summary>Gets the databases reported by the last successful connection test.</summary>
    public ObservableCollection<string> Databases { get; } = new();

    /// <summary>Gets the current validation findings.</summary>
    public ObservableCollection<ValidationIssue> Issues { get; } = new();

    /// <summary>Gets the supplied documents stored with the project, in add order (FR-INP-06).</summary>
    public ObservableCollection<SuppliedDocumentItem> SuppliedDocuments { get; } = new();

    /// <summary>Gets the classes the Type column offers.</summary>
    public IReadOnlyList<SuppliedDocumentTypeOption> SuppliedTypeOptions { get; } = new[]
    {
        new SuppliedDocumentTypeOption(SuppliedDocumentType.RequirementDocument, "Requirement document"),
        new SuppliedDocumentTypeOption(SuppliedDocumentType.TestCases, "Test cases"),
        new SuppliedDocumentTypeOption(SuppliedDocumentType.FlowDiagram, "Flow diagram"),
        new SuppliedDocumentTypeOption(SuppliedDocumentType.DesignNote, "Design note"),
        new SuppliedDocumentTypeOption(SuppliedDocumentType.UserManual, "User manual"),
        new SuppliedDocumentTypeOption(SuppliedDocumentType.Other, "Other")
    };

    /// <summary>Gets the counter chip text.</summary>
    public string SuppliedCountText => $"{SuppliedDocuments.Count} of {SuppliedDocumentStore.MaxDocuments} files";

    /// <summary>Gets a value indicating whether the supplied-document table is shown.</summary>
    public bool HasSuppliedDocuments => SuppliedDocuments.Count > 0;

    /// <summary>Gets the accepted types line.</summary>
    public string SuppliedTypesText => "md, txt, docx, xlsx, pptx, pdf, vsdx, png, jpg" +
        ". Old formats such as doc, xls, ppt and vsd are not accepted.";

    /// <summary>Gets a value indicating whether the last connection test succeeded.</summary>
    public bool HasValidDatabaseInput => ConnectionSucceeded && !string.IsNullOrWhiteSpace(SelectedDatabase);

    /// <summary>Gets a value indicating whether a source folder was inventoried successfully.</summary>
    public bool HasValidCodeInput => !string.IsNullOrWhiteSpace(SourceRoot) && Directory.Exists(SourceRoot) && IsReadable(SourceRoot);

    /// <summary>Gets a value indicating whether a run could start from the current inputs.</summary>
    public bool CanRun => (HasValidCodeInput || HasValidDatabaseInput) && !IsModelRequired;

    /// <summary>Gets a value indicating whether any validation finding blocks progress.</summary>
    public bool HasErrors => Issues.Any(issue => issue.IsError);

    /// <summary>Gets a value indicating whether the findings card should be shown.</summary>
    public bool ShowFindings => HasErrors &&
        (HasProject || !string.IsNullOrWhiteSpace(SourceRoot) || !string.IsNullOrWhiteSpace(Server));

    /// <summary>Gets a value indicating whether recent project folders should be offered.</summary>
    public bool HasRecentProjectFolders => RecentProjectFolders.Count > 0;

    /// <summary>Gets a value indicating whether recent source folders should be offered.</summary>
    public bool HasRecentSourceFolders => RecentSourceFolders.Count > 0;

    /// <summary>Gets a value indicating whether recent servers should be offered.</summary>
    public bool HasRecentServers => RecentServers.Count > 0;

    /// <summary>Gets the one-line hint shown in the footer.</summary>
    public string FooterHint => CanRun
        ? "Ready when you are. Nothing is written to your code or database."
        : "Add a source folder or a database to continue.";

    /// <summary>Gets the short readiness sentence shown beside the bottom action.</summary>
    public string ReadinessText => CanRun
        ? "Ready for analysis plan"
        : "Add a source folder or database to continue";

    /// <summary>Gets the compact source feedback strip: live scan status, then files, lines and frameworks.</summary>
    public string SourceSummaryText => HasScanResults
        ? $"{FilesCount:N0} files · {DescribeLines(LinesOfCode)} LOC · {TargetFrameworks}"
        : ScanStatusText;

    /// <summary>Gets the one-line validation summary.</summary>
    public string ValidationSummary => Issues.Count == 0
        ? "✔ No problems found."
        : Issues.Count == 1
            ? "▲ 1 item needs your attention."
            : $"▲ {Issues.Count} items need your attention.";

    /// <summary>Gets a value indicating whether Windows authentication is selected.</summary>
    public bool IsWindowsAuth
    {
        get => AuthMode == SqlAuthMode.Windows;
        set
        {
            if (value && AuthMode != SqlAuthMode.Windows)
            {
                AuthMode = SqlAuthMode.Windows;
            }
        }
    }

    /// <summary>Gets a value indicating whether SQL Server authentication is selected.</summary>
    public bool IsSqlAuth
    {
        get => AuthMode == SqlAuthMode.SqlPassword;
        set
        {
            if (value && AuthMode != SqlAuthMode.SqlPassword)
            {
                AuthMode = SqlAuthMode.SqlPassword;
            }
        }
    }

    /// <summary>Gets a value indicating whether the source scan can start.</summary>
    public bool CanScanSource => !IsScanning && !string.IsNullOrWhiteSpace(SourceRoot) && Directory.Exists(SourceRoot);

    /// <summary>Gets a value indicating whether a connection test can start.</summary>
    public bool CanTestConnection => !IsTestingConnection && !string.IsNullOrWhiteSpace(Server);

    /// <summary>
    /// Chooses the project folder.
    /// </summary>
    [RelayCommand]
    public void BrowseWorkspaceFolder()
    {
        var chosen = _folderPicker.PickFolder("Choose where to save the results", WorkspaceFolder);
        if (!string.IsNullOrWhiteSpace(chosen))
        {
            WorkspaceFolder = chosen;
        }
    }

    /// <summary>
    /// Changes the folder results are saved in.
    /// </summary>
    [RelayCommand]
    public void ChangeResultsFolder() => BrowseWorkspaceFolder();

    /// <summary>
    /// Chooses the source code folder; the scan starts as soon as a folder is chosen.
    /// </summary>
    [RelayCommand]
    public void BrowseSourceFolder()
    {
        var chosen = _folderPicker.PickFolder("Choose the source code folder", SourceRoot);
        if (!string.IsNullOrWhiteSpace(chosen))
        {
            SourceRoot = chosen;
            RememberSourceFolder(chosen);
        }
    }

    /// <summary>
    /// Creates a new project (FR-INP-01).
    /// </summary>
    [RelayCommand]
    public void CreateProject()
    {
        if (string.IsNullOrWhiteSpace(ProjectName) || string.IsNullOrWhiteSpace(WorkspaceFolder))
        {
            ProjectStatusText = "✖ Enter a project name and choose where to save the results.";
            return;
        }

        try
        {
            InputFiles.Clear();
            _latestAssets.Clear();
            var layout = _workspace.CreateWorkspace(WorkspaceFolder, ProjectName, ClientLabel, InputPaths());
            WorkspaceFolder = layout.RootDirectory;
            RememberProjectFolder(layout.RootDirectory);
            HasProject = true;
            SaveProjectNow(notifyUser: false);
            AutoSaveText = "Saved automatically";
            ProjectStatusText = $"✔ Project created. Results are saved in {layout.RootDirectory}.";
        }
        catch (IOException ex)
        {
            ProjectStatusText = $"✖ The project folder could not be created: {ex.Message} What to do: choose a folder you can write to.";
        }
        catch (UnauthorizedAccessException ex)
        {
            ProjectStatusText = $"✖ The project folder could not be created: {ex.Message} What to do: choose a folder you can write to.";
        }
    }

    /// <summary>
    /// Prompts the user to pick an existing project folder and opens it.
    /// </summary>
    [RelayCommand]
    public void SwitchProject()
    {
        var recentProject = RecentProjectFolders.FirstOrDefault(Directory.Exists) ?? WorkspaceFolder;
        var chosen = _folderPicker.PickFolder("Choose an existing AppBrief project folder", recentProject);
        if (string.IsNullOrWhiteSpace(chosen))
        {
            return;
        }

        WorkspaceFolder = chosen;
        OpenProject();
    }

    /// <summary>
    /// Opens an existing project (FR-INP-11).
    /// </summary>
    [RelayCommand]
    public void OpenProject()
    {
        if (string.IsNullOrWhiteSpace(WorkspaceFolder))
        {
            var recentProject = RecentProjectFolders.FirstOrDefault(Directory.Exists);
            var chosen = _folderPicker.PickFolder("Choose an existing AppBrief project folder", recentProject);
            if (string.IsNullOrWhiteSpace(chosen))
            {
                ProjectStatusText = "No project folder selected. Choose the folder that contains appbrief.json.";
                return;
            }

            WorkspaceFolder = chosen;
        }

        try
        {
            FlushAutoSave();
            InputFiles.Clear();
            _latestAssets.Clear();
            var layout = _workspace.OpenWorkspace(WorkspaceFolder);
            var project = _workspace.ReadProjectFile(layout.RootDirectory);

            WorkspaceFolder = layout.RootDirectory;
            ProjectName = project.ProjectName;
            ClientLabel = project.ClientLabel ?? string.Empty;
            _processingPolicy = project.ProcessingPolicy ?? ProjectProcessingPolicy.Default;
            _loadingAiSettings = true;
            ProcessingMode = _processingPolicy.Mode;
            DataClassification = _processingPolicy.Classification;
            CloudConsentAccepted = _processingPolicy.CloudConsentRecordedAtUtc is not null;
            ProviderProfileId = string.IsNullOrWhiteSpace(project.ProviderProfileId) ? "ollama" : project.ProviderProfileId;
            ProviderModelTag = project.ProviderModelTag ?? string.Empty;
            IsReplayOnly = project.AiReplayOnly;
            _loadingAiSettings = false;
            OnPropertyChanged(nameof(SelectableProviderProfiles));
            OnPropertyChanged(nameof(SelectedProviderProfile));
            OnPropertyChanged(nameof(KeyStatus));
            OnPropertyChanged(nameof(ProcessingModeBadge));
            OnPropertyChanged(nameof(ProviderBadge));
            OnPropertyChanged(nameof(ReplayBadge));
            OnPropertyChanged(nameof(CloudGateReason));
            RefreshCloudOptions();
            Server = project.DatabaseServer ?? string.Empty;
            AuthMode = Enum.TryParse<SqlAuthMode>(project.DatabaseAuthMode, ignoreCase: true, out var savedAuthMode)
                ? savedAuthMode
                : SqlAuthMode.Windows;
            TrustServerCertificate = project.DatabaseTrustServerCertificate;
            SelectedDatabase = project.DatabaseName;
            ConnectionSucceeded = false;
            ConnectionStatusText = string.IsNullOrWhiteSpace(Server)
                ? "Windows authentication is used by default."
                : "Saved database settings restored. Test the connection to continue.";
            LoadSuppliedDocuments(project.SuppliedDocuments);
            foreach (var entry in project.SuppliedDocuments ?? Array.Empty<SuppliedDocumentEntry>())
            {
                var path = Path.Combine(layout.RootDirectory, entry.StoredRelativePath);
                if (File.Exists(path)) RegisterInputFile(path, "ExistingDocument", relativePath: entry.StoredRelativePath);
            }

            var inputPaths = project.InputPaths;
            var firstInput = inputPaths is { Count: > 0 } ? inputPaths[0] : null;
            if (!string.IsNullOrWhiteSpace(firstInput))
            {
                SourceRoot = firstInput;
            }

            RememberProjectFolder(layout.RootDirectory);
            HasProject = true;
            AutoSaveText = "Saved automatically";
            ProjectStatusText = $"✔ Opened {project.ProjectName} from {layout.RootDirectory}.";

            if (!string.IsNullOrWhiteSpace(Server) &&
                (AuthMode == SqlAuthMode.Windows || !string.IsNullOrWhiteSpace(Password)))
            {
                _ = TestConnectionAsync();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException)
        {
            ProjectStatusText = $"✖ The project could not be opened: {ex.Message}";
            HasProject = false;
        }
    }

    /// <summary>
    /// Scans the source folder off the UI thread (FR-INP-03, UI-04).
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanScanSource))]
    public async Task ScanSourceAsync()
    {
        IsScanning = true;
        ScanStatusText = "… Reading the source folder. You can cancel at any time.";

        var cancellation = new CancellationTokenSource();
        var scanToken = new object();
        _scanCancellation = cancellation;
        _activeScan = scanToken;

        try
        {
            var progress = new Progress<InventoryScanProgress>(item =>
            {
                if (IsScanning && ReferenceEquals(_activeScan, scanToken))
                {
                    ScanStatusText = $"… {item.Message}";
                }
            });

            var inventory = await _inventoryService
                .ScanAsync(SourceRoot, progress, cancellation.Token)
                .ConfigureAwait(true);

            ProjectsCount = inventory.Projects.Count;
            FilesCount = inventory.TotalFiles;
            LinesOfCode = inventory.TotalLinesOfCode;
            TargetFrameworks = DescribeFrameworks(inventory);
            HasScanResults = true;
            foreach (var file in inventory.IncludedFiles.OrderBy(item => item.RelativePath, StringComparer.Ordinal))
            {
                RegisterInputFile(Path.Combine(SourceRoot, file.RelativePath), "Source", "Parsed", "Source file checked during analysis.", file.RelativePath);
            }
            ScanStatusText = $"✔ Scanned {inventory.TotalFiles} files in {inventory.Projects.Count} {(inventory.Projects.Count == 1 ? "project" : "projects")}.";
        }
        catch (OperationCanceledException)
        {
            ScanStatusText = "— Scan cancelled. Nothing was changed.";
        }
        catch (UnauthorizedAccessException)
        {
            ScanStatusText = "✖ Part of the source folder could not be read because permission was denied. What to do: use an account that can read the folder, or exclude that folder.";
        }
        catch (DirectoryNotFoundException ex)
        {
            ScanStatusText = $"✖ {ex.Message} What to do: pick an existing source folder.";
        }
        catch (IOException ex)
        {
            ScanStatusText = $"✖ The source folder could not be read: {ex.Message} What to do: check that the drive is connected and the files are not locked.";
        }
        catch (System.Text.DecoderFallbackException)
        {
            ScanStatusText = "✖ A source file uses an encoding that could not be read. What to do: save that file as UTF-8 and scan again.";
        }
        finally
        {
            if (ReferenceEquals(_scanCancellation, cancellation))
            {
                _scanCancellation = null;
            }

            if (ReferenceEquals(_activeScan, scanToken))
            {
                _activeScan = null;
            }

            cancellation.Dispose();
            IsScanning = false;
            RefreshValidation();
        }
    }

    /// <summary>
    /// Cancels a running scan.
    /// </summary>
    [RelayCommand]
    public void CancelScan()
    {
        _scanCancellation?.Cancel();
    }

    /// <summary>
    /// Fills the source folder from a recent-folder chip; the scan starts on the next tick.
    /// </summary>
    /// <param name="path">Recent source folder.</param>
    [RelayCommand]
    public void SelectRecentSourceFolder(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path))
        {
            SourceRoot = path;
        }
    }

    /// <summary>
    /// Fills the server from a recent-server chip.
    /// </summary>
    /// <param name="server">Recent SQL Server name.</param>
    [RelayCommand]
    public void SelectRecentServer(string? server)
    {
        if (!string.IsNullOrWhiteSpace(server))
        {
            Server = server;
        }
    }

    /// <summary>
    /// Tests the SQL Server connection (FR-INP-04, FR-INP-12).
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanTestConnection))]
    public async Task TestConnectionAsync()
    {
        IsTestingConnection = true;
        ConnectionFailed = false;
        ConnectionSucceeded = false;
        ConnectionStatusText = "… Testing the connection.";

        try
        {
            var database = string.IsNullOrWhiteSpace(SelectedDatabase) ? "master" : SelectedDatabase;
            var options = new SqlConnectionOptions(
                Server,
                database,
                AuthMode,
                AuthMode == SqlAuthMode.SqlPassword ? UserName : null,
                AuthMode == SqlAuthMode.SqlPassword ? Password : null,
                TrustServerCertificate);

            var result = await _connectionTester.TestConnectionAsync(options).ConfigureAwait(true);

            if (result.IsSuccess)
            {
                ConnectionSucceeded = true;
                var previousDb = SelectedDatabase;
                Databases.Clear();
                foreach (var name in result.AccessibleDatabases ?? Array.Empty<string>())
                {
                    Databases.Add(name);
                }

                SelectedDatabase = !string.IsNullOrWhiteSpace(previousDb)
                    ? Databases.FirstOrDefault(db => string.Equals(db, previousDb, StringComparison.OrdinalIgnoreCase))
                        ?? (Databases.Count > 0 ? Databases[0] : null)
                    : (Databases.Count > 0 ? Databases[0] : null);
                ConnectionStatusText = $"✔ Connected. {Databases.Count} databases found.";
                RememberServer(Server);
                SaveDatabaseCredential();
                SaveProjectNow(notifyUser: false);
            }
            else
            {
                ConnectionFailed = true;
                ConnectionStatusText = $"✖ {result.ErrorMessage} What to do: {result.ActionableFix}";
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ConnectionFailed = true;
            ConnectionStatusText = $"✖ {ex.Message} What to do: fill in the server, user name and password.";
        }
        finally
        {
            IsTestingConnection = false;
            RefreshValidation();
        }
    }

    /// <summary>Gets the delay used to coalesce auto-save writes.</summary>
    public const int AutoSaveDelayMilliseconds = 500;

    /// <summary>
    /// Builds the run request from the current inputs (FR-PRG-01).
    /// </summary>
    /// <returns>The request, or null when no usable input exists.</returns>
    public RunRequest? BuildRunRequest()
    {
        if (string.IsNullOrWhiteSpace(WorkspaceFolder) || string.IsNullOrWhiteSpace(ProjectName))
        {
            return null;
        }

        var database = ConnectionSucceeded && !string.IsNullOrWhiteSpace(SelectedDatabase)
            ? new SqlConnectionOptions(
                Server,
                SelectedDatabase,
                AuthMode,
                AuthMode == SqlAuthMode.SqlPassword ? UserName : null,
                AuthMode == SqlAuthMode.SqlPassword ? Password : null,
                TrustServerCertificate)
            : null;

        return new RunRequest(
            WorkspaceFolder,
            ProjectName,
            HasValidCodeInput ? SourceRoot : null,
            database,
            SelectedDatabase);
    }

    /// <summary>
    /// Adds files chosen with the picker (FR-INP-06).
    /// </summary>
    [RelayCommand(CanExecute = nameof(HasProject))]
    public async Task AddSuppliedDocumentsAsync()
    {
        if (!HasProject)
        {
            SuppliedStatusText = "Create the project first so the files have a place to live.";
            return;
        }

        var files = _filePicker.PickFiles("Add project input files");
        await AddSuppliedFilesAsync(files).ConfigureAwait(true);
    }

    /// <summary>
    /// Adds files dropped on the drop zone or chosen with the picker (FR-INP-06).
    /// </summary>
    /// <param name="paths">Files to copy into the project.</param>
    /// <returns>A task that completes when every file has been handled.</returns>
    public async Task AddSuppliedFilesAsync(IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        if (!HasProject || string.IsNullOrWhiteSpace(WorkspaceFolder))
        {
            SuppliedStatusText = "Create the project first so the files have a place to live.";
            return;
        }

        var messages = new List<string>();
        var added = 0;

        foreach (var path in paths)
        {
            var inputRowCount = InputFiles.Count;
            RegisterInputFile(path);
            var inputRowIndex = InputFiles.Count > inputRowCount ? inputRowCount : -1;
            var existing = SuppliedDocuments.Select(row => row.Entry).ToList();
            var result = await _suppliedStore.AddAsync(WorkspaceFolder, existing, path).ConfigureAwait(true);

            if (result is { IsAccepted: true, Entry: not null })
            {
                SuppliedDocuments.Add(new SuppliedDocumentItem(result.Entry, FormatSize(result.Entry.SizeBytes)));
                if (inputRowIndex >= 0 && inputRowIndex < InputFiles.Count)
                {
                    var inputRow = InputFiles[inputRowIndex];
                    InputFiles[inputRowIndex] = inputRow with { Asset = inputRow.Asset with { RelativePath = result.Entry.StoredRelativePath } };
                }
                added++;
            }
            else if (!string.IsNullOrWhiteSpace(result.Message))
            {
                messages.Add(result.Message);
            }
        }

        SuppliedStatusText = (added, messages.Count) switch
        {
            (0, 0) => "No files were chosen.",
            (0, _) => messages[0],
            (_, 0) => $"Saved {added} of {SuppliedDocuments.Count} files with the project.",
            _ => $"Saved {added}. {messages[0]}"
        };

        NotifySuppliedChanged();
        PersistSuppliedDocuments();
    }

    private void RegisterInputFile(string path, string? assetKind = null, string? statusOverride = null, string? messageOverride = null, string? relativePath = null)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists) return;
            var extension = info.Extension.ToUpperInvariant();
            using var stream = info.OpenRead();
            var hash = Convert.ToHexString(SHA256.HashData(stream));
            var key = Path.GetFullPath(path);
            _latestAssets.TryGetValue(key, out var previous);
            var version = previous is null ? 1 : int.TryParse(previous.Version, out var oldVersion) ? oldVersion + 1 : 2;
            var hasReader = extension is ".CS" or ".VB" or ".ASPX" or ".ASCX" or ".CONFIG" or ".CSPROJ" or ".SLN" or ".SQL"
                or ".MD" or ".TXT" or ".DOCX" or ".XLSX" or ".PPTX" or ".VSDX" or ".PDF";
            var status = statusOverride ?? (hasReader ? "Pending" : "NotSupportedYet");
            var message = messageOverride ?? (status == "NotSupportedYet"
                ? "Added. Reading this file type is not available yet."
                : extension is ".SQL" or ".BAK"
                    ? "Added. This database reference is ready for analysis."
                    : "Added. This file is ready for analysis.");
            if (previous is not null) message += " A new version was added; the earlier row remains listed.";
            if (previous is null && InputFiles.Any(row => string.Equals(row.Asset.ContentHash, hash, StringComparison.OrdinalIgnoreCase)))
                message += " This same file was already selected; a new row was added.";
            var projectHash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(WorkspaceFolder)))[..20];
            var asset = new InputAsset(
                "asset-" + Guid.NewGuid().ToString("N"), "project-" + projectHash, info.Name, relativePath ?? Path.GetFileName(path), extension,
                hash, version.ToString(System.Globalization.CultureInfo.InvariantCulture), previous?.AssetId,
                assetKind ?? (extension is ".SQL" or ".BAK" ? "DatabaseReference" : "ExistingDocument"), status,
                _timeProvider.GetUtcNow(), true);
            _latestAssets[key] = asset;
            InputFiles.Add(new InputAssetStatusRow(asset, info.Length, status, message));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            InputFiles.Add(new InputAssetStatusRow(new InputAsset("asset-" + Guid.NewGuid().ToString("N"), "project", Path.GetFileName(path), Path.GetFileName(path), Path.GetExtension(path), string.Empty,
                "1", null, "File", "Failed", _timeProvider.GetUtcNow(), true), 0, "Failed", "The file could not be read. Check that it exists and that you have permission to open it."));
        }
    }

    /// <summary>
    /// Removes a supplied document from the project, leaving the original file untouched.
    /// </summary>
    /// <param name="row">Row chosen by the user.</param>
    [RelayCommand]
    public void RemoveSuppliedDocument(SuppliedDocumentItem? row)
    {
        if (row is null || string.IsNullOrWhiteSpace(WorkspaceFolder))
        {
            return;
        }

        if (!_suppliedStore.Remove(WorkspaceFolder, row.Entry))
        {
            SuppliedStatusText = "The copy could not be removed. Close any program using it and try again.";
            return;
        }

        SuppliedDocuments.Remove(row);
        SuppliedStatusText = $"Removed {row.FileName} from the project. The original file was not changed.";
        NotifySuppliedChanged();
        PersistSuppliedDocuments();
    }

    /// <summary>
    /// Changes the class of a supplied document and saves it.
    /// </summary>
    /// <param name="row">Row being edited.</param>
    /// <param name="type">New class.</param>
    public void ChangeSuppliedType(SuppliedDocumentItem? row, SuppliedDocumentType type)
    {
        if (row is null || row.Entry.Type == type)
        {
            return;
        }

        var index = SuppliedDocuments.IndexOf(row);
        if (index < 0)
        {
            return;
        }

        var updated = row.Entry with { Type = type };
        SuppliedDocuments[index] = new SuppliedDocumentItem(updated, row.SizeText);
        PersistSuppliedDocuments();
    }

    /// <summary>
    /// Saves the current supplied-document list in the project file.
    /// </summary>
    public void PersistSuppliedDocuments()
    {
        if (HasProject)
        {
            SaveProjectNow();
        }
    }

    /// <summary>
    /// Moves on to the analysis plan.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRun))]
    public void Continue()
    {
        FlushAutoSave();
        ContinueRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Writes any pending project change now (navigation, project switch, app close).
    /// </summary>
    public void FlushAutoSave()
    {
        _saveTimer?.Dispose();
        _saveTimer = null;

        if (!_savePending)
        {
            return;
        }

        _savePending = false;
        SaveProjectNow();
    }

    /// <summary>
    /// Recomputes validation findings, enabled states and step inputs (FR-INP-12).
    /// </summary>
    public void RefreshValidation()
    {
        Issues.Clear();

        if (string.IsNullOrWhiteSpace(ProjectName))
        {
            Issues.Add(new ValidationIssue("The project name is missing.", "Enter a name such as the application you are documenting.", true));
        }

        if (string.IsNullOrWhiteSpace(WorkspaceFolder))
        {
            Issues.Add(new ValidationIssue("The results folder is not set.", "Choose the folder where results may be written.", true));
        }
        else if (!Directory.Exists(WorkspaceFolder))
        {
            Issues.Add(new ValidationIssue("The results folder does not exist yet.", "It is created when you create the project.", false));
        }

        if (!string.IsNullOrWhiteSpace(SourceRoot))
        {
            if (!Directory.Exists(SourceRoot))
            {
                Issues.Add(new ValidationIssue("The source folder was not found.", "Check the path or pick the folder again.", true));
            }
            else if (!IsReadable(SourceRoot))
            {
                Issues.Add(new ValidationIssue("The source folder cannot be read.", "Use an account that can read the folder, or pick another folder.", true));
            }
        }

        if (!string.IsNullOrWhiteSpace(Server))
        {
            if (AuthMode == SqlAuthMode.SqlPassword && string.IsNullOrWhiteSpace(UserName))
            {
                Issues.Add(new ValidationIssue("SQL Server authentication needs a user name.", "Enter the SQL login name, or switch to Windows authentication.", true));
            }

            if (AuthMode == SqlAuthMode.SqlPassword && string.IsNullOrEmpty(Password))
            {
                Issues.Add(new ValidationIssue("SQL Server authentication needs a password.", "Type the password. It stays in memory for this session only.", true));
            }
        }

        OnPropertyChanged(nameof(HasErrors));
        OnPropertyChanged(nameof(ShowFindings));
        OnPropertyChanged(nameof(ValidationSummary));
        OnPropertyChanged(nameof(HasValidCodeInput));
        OnPropertyChanged(nameof(HasValidDatabaseInput));
        OnPropertyChanged(nameof(CanRun));
        OnPropertyChanged(nameof(FooterHint));
        OnPropertyChanged(nameof(ReadinessText));
        OnPropertyChanged(nameof(CanScanSource));
        OnPropertyChanged(nameof(CanTestConnection));
        ScanSourceCommand.NotifyCanExecuteChanged();
        TestConnectionCommand.NotifyCanExecuteChanged();
        ContinueCommand.NotifyCanExecuteChanged();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _scanCancellation?.Dispose();
        _scanCancellation = null;
        _saveTimer?.Dispose();
        _saveTimer = null;
        _modelRefreshTimer?.Dispose();
        _modelRefreshTimer = null;
    }

    partial void OnProjectNameChanged(string value)
    {
        SuggestResultsFolder();
        AutoSaveProject();
        RefreshValidation();
    }

    partial void OnClientLabelChanged(string value) => AutoSaveProject();

    partial void OnWorkspaceFolderChanged(string value)
    {
        HasProject = !string.IsNullOrWhiteSpace(value) && File.Exists(Path.Combine(value, WorkspaceService.ProjectFileName));
        LoadDatabaseCredential();
        AutoSaveProject();
        RefreshValidation();
    }

    partial void OnSourceRootChanged(string value)
    {
        AutoSaveProject();
        RefreshValidation();
        StartScanIfPossible();
    }

    partial void OnHasScanResultsChanged(bool value) => OnPropertyChanged(nameof(SourceSummaryText));

    partial void OnScanStatusTextChanged(string value) => OnPropertyChanged(nameof(SourceSummaryText));

    partial void OnServerChanged(string value)
    {
        LoadDatabaseCredential();
        RefreshValidation();
    }

    partial void OnUserNameChanged(string value) => RefreshValidation();

    partial void OnPasswordChanged(string value) => RefreshValidation();

    partial void OnSelectedDatabaseChanged(string? value) => RefreshValidation();

    partial void OnAuthModeChanged(SqlAuthMode value)
    {
        OnPropertyChanged(nameof(IsWindowsAuth));
        OnPropertyChanged(nameof(IsSqlAuth));
        if (value == SqlAuthMode.Windows)
        {
            Password = string.Empty;
            _loadedCredentialKey = null;
        }
        else
        {
            LoadDatabaseCredential();
        }
        RefreshValidation();
    }

    partial void OnConnectionSucceededChanged(bool value) => RefreshValidation();

    private string GetDatabaseCredentialKey()
    {
        var projectKey = string.IsNullOrWhiteSpace(WorkspaceFolder)
            ? "default"
            : Path.GetFullPath(WorkspaceFolder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return $"sql/{projectKey}/{Server.Trim().ToUpperInvariant()}";
    }

    private void LoadDatabaseCredential()
    {
        if (_secureSecretStore is null || AuthMode != SqlAuthMode.SqlPassword || string.IsNullOrWhiteSpace(Server))
        {
            return;
        }

        try
        {
            var key = GetDatabaseCredentialKey();
            if (string.Equals(_loadedCredentialKey, key, StringComparison.Ordinal))
            {
                return;
            }

            _loadedCredentialKey = key;
            Password = _secureSecretStore.TryGet(key, out var savedPassword) ? savedPassword ?? string.Empty : string.Empty;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or System.ComponentModel.Win32Exception or System.Security.Cryptography.CryptographicException or PlatformNotSupportedException)
        {
            Password = string.Empty;
            ConnectionStatusText = "Saved database credentials could not be opened. Re-enter the password and test the connection.";
        }
    }

    private void SaveDatabaseCredential()
    {
        if (_secureSecretStore is null || AuthMode != SqlAuthMode.SqlPassword || string.IsNullOrEmpty(Password))
        {
            return;
        }

        try
        {
            var key = GetDatabaseCredentialKey();
            _secureSecretStore.Save(key, Password);
            _loadedCredentialKey = key;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or System.ComponentModel.Win32Exception or System.Security.Cryptography.CryptographicException or PlatformNotSupportedException)
        {
            ConnectionStatusText = "Connected, but the password could not be saved securely. It will need to be entered again next time.";
        }
    }

    private void StartScanIfPossible()
    {
        if (!IsScanning && !string.IsNullOrWhiteSpace(SourceRoot) && Directory.Exists(SourceRoot))
        {
            ScanSourceCommand.Execute(null);
        }
    }

    private void AutoSaveProject()
    {
        if (!HasProject || string.IsNullOrWhiteSpace(WorkspaceFolder) || string.IsNullOrWhiteSpace(ProjectName))
        {
            return;
        }

        // Coalesce keystrokes into one write about half a second later (FR-SET-02, NFR-PRF-03).
        _savePending = true;
        _saveTimer?.Dispose();
        _saveTimer = _timeProvider.CreateTimer(
            _ => SaveProjectFromTimer(),
            null,
            TimeSpan.FromMilliseconds(AutoSaveDelayMilliseconds),
            Timeout.InfiniteTimeSpan);
    }

    private void SaveProjectFromTimer()
    {
        // The timer runs off the UI thread, so it writes the file without raising bound-property changes.
        if (!_savePending)
        {
            return;
        }

        _savePending = false;
        SaveProjectNow(notifyUser: false);
    }

    private void SaveProjectNow(bool notifyUser = true)
    {
        if (!HasProject || string.IsNullOrWhiteSpace(WorkspaceFolder) || string.IsNullOrWhiteSpace(ProjectName))
        {
            return;
        }

        try
        {
            var existing = _workspace.ReadProjectFile(WorkspaceFolder);
            var project = new WorkspaceProjectFile(
                ProjectName: ProjectName.Trim(),
                FormatVersion: _workspace.CurrentFormatVersion,
                ClientLabel: string.IsNullOrWhiteSpace(ClientLabel) ? null : ClientLabel.Trim(),
                InputPaths: InputPaths(),
                CreatedAtUtc: existing.CreatedAtUtc,
                LastOpenedAtUtc: DateTimeOffset.UtcNow,
                SuppliedDocuments: SuppliedDocuments.Select(row => row.Entry).ToList(),
                ProcessingPolicy: _processingPolicy,
                ProviderProfileId: ProviderProfileId,
                ProviderModelTag: ProviderModelTag,
                AiReplayOnly: IsReplayOnly,
                DatabaseServer: string.IsNullOrWhiteSpace(Server) ? null : Server.Trim(),
                DatabaseName: string.IsNullOrWhiteSpace(SelectedDatabase) ? null : SelectedDatabase.Trim(),
                DatabaseAuthMode: AuthMode.ToString(),
                DatabaseTrustServerCertificate: TrustServerCertificate);

            _workspace.SaveProjectFile(WorkspaceFolder, project);
            if (notifyUser)
            {
                AutoSaveText = "Saved automatically";
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            if (notifyUser)
            {
                AutoSaveText = "Not saved: " + ex.Message;
            }
        }
    }

    private void SaveAiSettings()
    {
        if (_loadingAiSettings) return;
        OnPropertyChanged(nameof(ProcessingModeBadge));
        OnPropertyChanged(nameof(ProviderBadge));
        OnPropertyChanged(nameof(ReplayBadge));
        _preferences.SetAiPreferences(
            ProviderProfileId,
            ProviderModelTag,
            ProcessingMode.ToString(),
            DataClassification.ToString(),
            CloudConsentAccepted,
            IsReplayOnly);
        if (HasProject) SaveProjectNow();
    }

    private void LoadSuppliedDocuments(IReadOnlyList<SuppliedDocumentEntry>? entries)
    {
        SuppliedDocuments.Clear();

        foreach (var entry in entries ?? Array.Empty<SuppliedDocumentEntry>())
        {
            SuppliedDocuments.Add(new SuppliedDocumentItem(entry, FormatSize(entry.SizeBytes)));
        }

        SuppliedStatusText = SuppliedDocuments.Count == 0
            ? "Files are saved with the project. Reading them comes in a later release."
            : $"{SuppliedDocuments.Count} files are saved with this project.";
        NotifySuppliedChanged();
    }

    private void NotifySuppliedChanged()
    {
        OnPropertyChanged(nameof(SuppliedDocuments));
        OnPropertyChanged(nameof(SuppliedCountText));
        OnPropertyChanged(nameof(HasSuppliedDocuments));
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024} KB";
        }

        return $"{bytes / (1024 * 1024)} MB";
    }

    private void SuggestResultsFolder()
    {
        if (!string.IsNullOrWhiteSpace(WorkspaceFolder) || string.IsNullOrWhiteSpace(ProjectName))
        {
            return;
        }

        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (!string.IsNullOrEmpty(documents))
        {
            WorkspaceFolder = Path.Combine(documents, ProjectName.Trim());
        }
    }

    private static string DescribeFrameworks(SourceInventory inventory)
    {
        var frameworks = inventory.Projects
            .SelectMany(project => project.TargetFrameworks)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        return frameworks.Count == 0 ? "—" : string.Join(", ", frameworks);
    }

    private static string DescribeLines(int lines) => lines >= 1000
        ? (lines / 1000d).ToString("0.#", System.Globalization.CultureInfo.CurrentCulture) + "k"
        : lines.ToString("N0", System.Globalization.CultureInfo.CurrentCulture);

    private static bool IsReadable(string path)
    {
        try
        {
            using var entries = Directory.EnumerateFileSystemEntries(path).GetEnumerator();
            _ = entries.MoveNext();
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private IReadOnlyList<string> InputPaths()
    {
        return string.IsNullOrWhiteSpace(SourceRoot) ? Array.Empty<string>() : new[] { SourceRoot };
    }

    private void OnRecentProjectFolderChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _ = sender;
        _ = e;
        OnPropertyChanged(nameof(HasRecentProjectFolders));
    }

    private void OnRecentSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _ = sender;
        _ = e;
        OnPropertyChanged(nameof(HasRecentSourceFolders));
    }

    private void OnRecentServersChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _ = sender;
        _ = e;
        OnPropertyChanged(nameof(HasRecentServers));
    }

    private void RememberProjectFolder(string path)
    {
        var stored = _preferences.RememberWorkspace(path);
        RecentProjectFolders.Clear();
        foreach (var item in stored.RecentWorkspaces)
        {
            RecentProjectFolders.Add(item);
        }
    }

    private void RememberSourceFolder(string path)
    {
        var stored = _preferences.RememberSourceFolder(path);
        RecentSourceFolders.Clear();
        foreach (var item in stored.RecentSourceFolders)
        {
            RecentSourceFolders.Add(item);
        }
    }

    private void RememberServer(string server)
    {
        var stored = _preferences.RememberServer(server);
        RecentServers.Clear();
        foreach (var item in stored.RecentServers)
        {
            RecentServers.Add(item);
        }
    }

    private sealed class NoFilePicker : IFilePicker
    {
        public IReadOnlyList<string> PickFiles(string title) => Array.Empty<string>();
    }
}
