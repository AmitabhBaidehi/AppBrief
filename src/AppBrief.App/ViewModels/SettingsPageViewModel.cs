using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using AppBrief.App.Services;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Mascot;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>One provider shown in the settings dropdown with a friendly name.</summary>
public sealed record ProviderChoice(string Id, string Name, bool IsCloud);

/// <summary>Settings screen wrapper for project AI settings, privacy posture and cleanup tools (FR-SET-07, UI-06).</summary>
public sealed partial class SettingsPageViewModel : ObservableObject
{
    private readonly IMascotService? _mascot;

    /// <summary>Initializes the settings page.</summary>
    /// <param name="inputs">Shared inputs view model holding the project settings.</param>
    /// <param name="mascot">Optional Scout service used for connection feedback.</param>
    public SettingsPageViewModel(InputsViewModel inputs, IMascotService? mascot = null)
    {
        Inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
        _mascot = mascot;
        PropertyChangedEventManager.AddHandler(Inputs, OnInputsChanged, string.Empty);
        foreach (var profile in Inputs.ConnectableProviderProfiles)
        {
            Providers.Add(new ProviderChoice(profile.Id, FriendlyName(profile.Id, profile.Name), profile.IsCloud));
        }
    }

    public InputsViewModel Inputs { get; }

    /// <summary>Gets the provider dropdown choices with friendly names.</summary>
    public ObservableCollection<ProviderChoice> Providers { get; } = new();

    private static string FriendlyName(string id, string name) => id.ToUpperInvariant() switch
    {
        "GEMINI" when string.Equals(name, id, StringComparison.OrdinalIgnoreCase) => "Gemini",
        "GROQ" when string.Equals(name, id, StringComparison.OrdinalIgnoreCase) => "Groq",
        "OPENAI" when string.Equals(name, id, StringComparison.OrdinalIgnoreCase) => "OpenAI",
        "OLLAMA" when string.Equals(name, id, StringComparison.OrdinalIgnoreCase) => "Ollama (Local)",
        _ => name
    };

    [ObservableProperty]
    private string _cleanupStatus = string.Empty;

    [ObservableProperty]
    private bool _isDarkMode;

    [RelayCommand]
    private async Task ExportProfileAsync(CancellationToken cancellationToken)
    {
        var folder = string.IsNullOrWhiteSpace(Inputs.WorkspaceFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppBrief.Core.Identity.ProductIdentity.Instance.Name)
            : Inputs.WorkspaceFolder;
        var profilePath = Path.Combine(folder, "branding-profile.json");
        var snapshot = new Dictionary<string, string>
        {
            ["ProviderProfileId"] = Inputs.ProviderProfileId ?? string.Empty,
            ["ModelTag"] = Inputs.ProviderModelTag ?? string.Empty,
            ["IsDarkMode"] = IsDarkMode.ToString()
        };
        await DocumentWorkspaceTools.ExportProfileAsync(profilePath, snapshot, cancellationToken).ConfigureAwait(false);
        CleanupStatus = $"Exported settings profile to {profilePath}.";
    }

    [RelayCommand]
    private async Task ImportProfileAsync(CancellationToken cancellationToken)
    {
        var folder = string.IsNullOrWhiteSpace(Inputs.WorkspaceFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppBrief.Core.Identity.ProductIdentity.Instance.Name)
            : Inputs.WorkspaceFolder;
        var profilePath = Path.Combine(folder, "branding-profile.json");
        var snapshot = await DocumentWorkspaceTools.ImportProfileAsync<Dictionary<string, string>>(profilePath, cancellationToken).ConfigureAwait(false);
        if (snapshot is null)
        {
            CleanupStatus = "No branding-profile.json found to import.";
            return;
        }
        if (snapshot.TryGetValue("IsDarkMode", out var darkText) && bool.TryParse(darkText, out var dark))
        {
            IsDarkMode = dark;
        }
        CleanupStatus = $"Imported settings profile from {profilePath}.";
    }

    partial void OnIsDarkModeChanged(bool value)
    {
        var resources = Application.Current?.Resources;
        if (resources is null) return;
        resources["CreamBackgroundBrush"] = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(value ? "#161B18" : "#FAF6EC"));
        resources["PaperSurfaceBrush"] = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(value ? "#1E2521" : "#FFFDF8"));
        resources["InkPrimaryBrush"] = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(value ? "#E8ECE9" : "#1C2B24"));
    }

    [RelayCommand]
    private void ToggleDarkMode() => IsDarkMode = !IsDarkMode;

    [ObservableProperty]
    private bool _isDirty;

    [ObservableProperty]
    private bool _isTestingConnection;

    [ObservableProperty]
    private string _toastMessage = "Settings saved";

    [ObservableProperty]
    private bool _isToastVisible;

    /// <summary>Gets the workspace path shown in the cleanup card.</summary>
    public string WorkspaceFolderText => string.IsNullOrWhiteSpace(Inputs.WorkspaceFolder)
        ? "No project open yet."
        : Inputs.WorkspaceFolder;

    /// <summary>Gets a value indicating whether the last cleanup attempt reported a result.</summary>
    public bool HasCleanupStatus => !string.IsNullOrWhiteSpace(CleanupStatus);

    partial void OnCleanupStatusChanged(string value) => OnPropertyChanged(nameof(HasCleanupStatus));

    /// <summary>Gets the dynamic privacy explanation shown in the callout.</summary>
    public string PrivacyPosture => Inputs.IsReplayOnly
        ? "Saved results only: no new AI call is made. AppBrief replays cached responses where they exist and leaves gaps where they do not."
        : Inputs.CloudConsentAccepted && Inputs.ProcessingMode == ProcessingMode.CloudAllowed
            ? Inputs.DataClassification == DataClassification.Synthetic
                ? "Cloud is allowed for Redacted data only. Only synthetic, masked facts are sent to the selected provider; API keys stay on this computer."
                : "Cloud is allowed for Full project facts with your consent. API keys stay on this computer."
            : "Local only: analysis and document generation stay on this computer. Nothing is sent to a cloud provider.";

    /// <summary>Gets the connection row result text.</summary>
    public string ConnectionResultText
    {
        get
        {
            if (IsTestingConnection)
            {
                return "Testing the connection…";
            }

            if (Inputs.ProviderConnectionSucceeded)
            {
                return $"✓ Connected · {Inputs.AvailableModelOptions.Count} models available";
            }

            return !string.IsNullOrWhiteSpace(Inputs.AiSettingsMessage)
                ? Inputs.AiSettingsMessage
                : Inputs.IsCloudProfile
                    ? "Test the connection to load the models for this provider."
                    : "Check that Ollama is running on this computer, then test the connection.";
        }
    }

    /// <summary>Gets a value indicating whether the last connection attempt failed with a message.</summary>
    public bool HasConnectionError => !Inputs.ProviderConnectionSucceeded
        && !IsTestingConnection
        && !string.IsNullOrWhiteSpace(Inputs.AiSettingsMessage);

    /// <summary>Gets a value indicating whether the selected provider is Ollama.</summary>
    public bool IsLocalProvider => !Inputs.IsCloudProfile;

    /// <summary>Optional confirmation hook for testing destructive actions (UI-06).</summary>
    public Func<string, string, bool>? ConfirmAction { get; set; }

    /// <summary>Marks the page as having unsaved changes.</summary>
    public void MarkDirty()
    {
        if (!IsDirty)
        {
            IsDirty = true;
        }
    }

    /// <summary>Tests the selected provider and feeds Scout the outcome.</summary>
    [RelayCommand]
    public async Task TestConnectionAsync()
    {
        if (IsTestingConnection)
        {
            return;
        }

        IsTestingConnection = true;
        OnPropertyChanged(nameof(ConnectionResultText));
        OnPropertyChanged(nameof(HasConnectionError));
        try
        {
            await Inputs.TestProviderConnectionCommand.ExecuteAsync(null).ConfigureAwait(true);
        }
        finally
        {
            IsTestingConnection = false;
            OnPropertyChanged(nameof(ConnectionResultText));
            OnPropertyChanged(nameof(HasConnectionError));
            OnPropertyChanged(nameof(IsLocalProvider));
        }

        var providerName = Inputs.SelectedProviderProfile?.Name ?? Inputs.ProviderProfileId;
        if (Inputs.ProviderConnectionSucceeded)
        {
            _mascot?.SetState(MascotState.Success, $"Connected to {providerName}. The model list is ready.");
        }
        else
        {
            _mascot?.SetState(MascotState.Warning, $"I could not connect to {providerName}. Check the API key, the local service and the network, then test again.");
        }
    }

    /// <summary>Saves the current settings and clears the unsaved marker.</summary>
    [RelayCommand]
    public void Save()
    {
        Inputs.SaveSettingsCommand.Execute(null);
        IsDirty = false;
        ToastMessage = "Settings saved";
        IsToastVisible = true;
    }

    /// <summary>Restores local-only privacy defaults and the local provider.</summary>
    [RelayCommand]
    public void ResetToDefaults()
    {
        Inputs.IsReplayOnly = false;
        Inputs.CloudConsentAccepted = false;
        Inputs.ProcessingMode = ProcessingMode.LocalOnly;
        Inputs.DataClassification = DataClassification.Synthetic;
        Inputs.ProviderProfileId = "ollama";
        Inputs.ProviderModelTag = string.Empty;
        Inputs.SaveSettingsCommand.Execute(null);
        IsDirty = false;
        ToastMessage = "Defaults restored";
        IsToastVisible = true;
    }

    [RelayCommand]
    private void DismissToast() => IsToastVisible = false;

    private void OnInputsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Inputs.ProcessingMode) or nameof(Inputs.DataClassification)
            or nameof(Inputs.CloudConsentAccepted) or nameof(Inputs.IsReplayOnly))
        {
            OnPropertyChanged(nameof(PrivacyPosture));
        }

        if (e.PropertyName is nameof(Inputs.WorkspaceFolder))
        {
            OnPropertyChanged(nameof(WorkspaceFolderText));
        }

        if (e.PropertyName is nameof(Inputs.AiSettingsMessage) or nameof(Inputs.ProviderConnectionSucceeded)
            or nameof(Inputs.ProviderProfileId))
        {
            OnPropertyChanged(nameof(ConnectionResultText));
            OnPropertyChanged(nameof(HasConnectionError));
            OnPropertyChanged(nameof(IsLocalProvider));
        }
    }

    [RelayCommand]
    private void ClearCache()
    {
        if (string.IsNullOrWhiteSpace(Inputs.WorkspaceFolder))
        {
            CleanupStatus = "Open a project first.";
            return;
        }

        const string title = "Clear cached files";
        const string message = "This will permanently delete cached AI responses and diagram cache files in the results folder. Continue?";
        if (!ConfirmDestructiveAction(title, message))
        {
            CleanupStatus = "Cache cleanup cancelled.";
            return;
        }

        var deleted = 0;
        foreach (var sub in new[] { "ai-cache", "cache", "diagrams", Path.Combine("outputs", "ai-cache"), Path.Combine("outputs", "diagrams") })
        {
            var path = Path.Combine(Inputs.WorkspaceFolder, sub);
            if (!Directory.Exists(path))
            {
                continue;
            }

            Directory.Delete(path, recursive: true);
            deleted++;
        }

        CleanupStatus = deleted == 0
            ? "No cache folders found to remove."
            : $"Removed {deleted} cache folder(s).";
    }

    [RelayCommand]
    private void ClearOutputs()
    {
        if (string.IsNullOrWhiteSpace(Inputs.WorkspaceFolder))
        {
            CleanupStatus = "Open a project first.";
            return;
        }

        const string title = "Clear generated outputs";
        const string message = "This will permanently delete all generated documents and exports in the outputs folder. Continue?";
        if (!ConfirmDestructiveAction(title, message))
        {
            CleanupStatus = "Output cleanup cancelled.";
            return;
        }

        var outputs = Path.Combine(Inputs.WorkspaceFolder, "outputs");
        if (!Directory.Exists(outputs))
        {
            CleanupStatus = "No outputs folder found to remove.";
            return;
        }

        Directory.Delete(outputs, recursive: true);
        CleanupStatus = "Removed generated outputs folder.";
    }

    private bool ConfirmDestructiveAction(string title, string message)
    {
        if (ConfirmAction is not null)
        {
            return ConfirmAction(title, message);
        }

        return Application.Current is not null
            && MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }
}
