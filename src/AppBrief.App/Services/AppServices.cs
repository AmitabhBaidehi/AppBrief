using System.ComponentModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using AppBrief.App.Run;
using AppBrief.Contracts.Configuration;
using AppBrief.Contracts.Mascot;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Scanning;

namespace AppBrief.App.Services;

/// <summary>
/// Owns the current mascot state and its contextual message (FR-MAS-01).
/// </summary>
public sealed class MascotService : IMascotService, INotifyPropertyChanged, IDisposable
{
    private readonly TimeProvider _timeProvider;
    private readonly IUiDispatcher? _dispatcher;
    private readonly IUserPreferencesStore? _preferences;
    private readonly ITimer? _idleTimer;
    private MascotState _currentState = MascotState.Idle;
    private MascotIdleGesture _currentIdleGesture = MascotIdleGesture.HeadTilt;
    private string? _currentTooltip;
    private bool _isVisible;
    private bool _isMinimized;
    private bool _disposed;

    /// <summary>
    /// Initializes the mascot state owner.
    /// </summary>
    /// <param name="timeProvider">Clock used for inactivity timing.</param>
    /// <param name="dispatcher">UI dispatcher for timer callbacks.</param>
    /// <param name="preferences">User store for the visibility preference.</param>
    public MascotService(
        TimeProvider? timeProvider = null,
        IUiDispatcher? dispatcher = null,
        IUserPreferencesStore? preferences = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
        _dispatcher = dispatcher;
        _preferences = preferences;
        _isVisible = _preferences?.Load().MascotVisible ?? true;
        if (_dispatcher is not null)
        {
            _idleTimer = _timeProvider.CreateTimer(OnIdleTimer, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            ScheduleForState();
        }

        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public MascotState CurrentState
    {
        get => _currentState;
        private set
        {
            if (_currentState == value)
            {
                return;
            }

            _currentState = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentState)));
        }
    }

    /// <inheritdoc />
    public string? CurrentTooltip
    {
        get => _currentTooltip;
        private set
        {
            if (string.Equals(_currentTooltip, value, StringComparison.Ordinal))
            {
                return;
            }

            _currentTooltip = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentTooltip)));
        }
    }

    /// <inheritdoc />
    public MascotIdleGesture CurrentIdleGesture
    {
        get => _currentIdleGesture;
        private set
        {
            if (_currentIdleGesture == value)
            {
                return;
            }

            _currentIdleGesture = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentIdleGesture)));
        }
    }

    /// <inheritdoc />
    public bool IsAnimationEnabled => SystemParameters.ClientAreaAnimation;

    /// <inheritdoc />
    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_isVisible == value)
            {
                return;
            }

            _preferences?.SetMascotVisible(value);
            _isVisible = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsVisible)));
            if (!value && CurrentState == MascotState.RandomIdle)
            {
                CurrentState = MascotState.Idle;
                CurrentTooltip = null;
                CurrentIdleGesture = MascotIdleGesture.HeadTilt;
            }

            ScheduleForState();
        }
    }

    /// <inheritdoc />
    public bool IsMinimized
    {
        get => _isMinimized;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_isMinimized == value)
            {
                return;
            }

            _isMinimized = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsMinimized)));
        }
    }

    /// <inheritdoc />
    public void SetState(MascotState state, string? tooltip = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!Enum.IsDefined(state))
        {
            throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown mascot state.");
        }

        CurrentState = state;
        CurrentTooltip = string.IsNullOrWhiteSpace(tooltip) ? null : tooltip.Trim();
        if (state != MascotState.RandomIdle)
        {
            CurrentIdleGesture = MascotIdleGesture.HeadTilt;
        }
        ScheduleForState();
    }

    /// <inheritdoc />
    public void NotifyUserActivity()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (CurrentState == MascotState.RandomIdle)
        {
            CurrentState = MascotState.Idle;
            CurrentTooltip = null;
        }

        ScheduleForState();
    }

    /// <inheritdoc />
    public void PerformGreeting()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!IsVisible || CurrentState is MascotState.Scanning or MascotState.Generating or MascotState.Warning)
        {
            return;
        }

        CurrentIdleGesture = MascotIdleGesture.Wave;
        CurrentState = MascotState.RandomIdle;
        CurrentTooltip = "Hello! Ready when you are.";
        ScheduleForState();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _idleTimer?.Dispose();
        SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
    }

    private void ScheduleForState()
    {
        if (_idleTimer is null)
        {
            return;
        }

        var dueTime = !IsVisible ? Timeout.InfiniteTimeSpan : CurrentState switch
        {
            MascotState.Idle => TimeSpan.FromSeconds(RandomNumberGenerator.GetInt32(20, 31)),
            MascotState.RandomIdle => TimeSpan.FromSeconds(2),
            _ => Timeout.InfiniteTimeSpan
        };

        _idleTimer.Change(dueTime, Timeout.InfiniteTimeSpan);
    }

    private void OnIdleTimer(object? state)
    {
        _ = state;
        _dispatcher?.Invoke(() =>
        {
            if (_disposed)
            {
                return;
            }

            if (CurrentState == MascotState.Idle)
            {
                var gesture = (MascotIdleGesture)RandomNumberGenerator.GetInt32(3);
                var tooltip = gesture switch
                {
                    MascotIdleGesture.HeadTilt => "Taking a quick look around.",
                    MascotIdleGesture.Wave => "Waving hello while things are quiet.",
                    _ => "Inspecting the analysis blueprint."
                };
                CurrentIdleGesture = gesture;
                CurrentState = MascotState.RandomIdle;
                CurrentTooltip = tooltip;
            }
            else if (CurrentState == MascotState.RandomIdle)
            {
                CurrentState = MascotState.Idle;
                CurrentTooltip = null;
                CurrentIdleGesture = MascotIdleGesture.HeadTilt;
            }

            ScheduleForState();
        });
    }

    private void OnSystemParametersChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = sender;
        if (string.Equals(e.PropertyName, nameof(SystemParameters.ClientAreaAnimation), StringComparison.Ordinal))
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsAnimationEnabled)));
        }
    }
}

/// <summary>
/// Picks a folder for the user (FR-INP-02).
/// </summary>
public interface IFolderPicker
{
    /// <summary>
    /// Shows a folder picker.
    /// </summary>
    /// <param name="title">Dialog title.</param>
    /// <param name="initialDirectory">Folder to start in, when it exists.</param>
    /// <returns>The chosen folder, or null when cancelled.</returns>
    string? PickFolder(string title, string? initialDirectory);
}

/// <inheritdoc />
public sealed class FolderPicker : IFolderPicker
{
    /// <inheritdoc />
    public string? PickFolder(string title, string? initialDirectory)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = title,
            Multiselect = false
        };

        if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
}

/// <summary>
/// Picks one or more files for the user (FR-INP-06).
/// </summary>
public interface IFilePicker
{
    /// <summary>
    /// Shows a multi-select file picker.
    /// </summary>
    /// <param name="title">Dialog title.</param>
    /// <returns>The chosen files, or an empty list when cancelled.</returns>
    IReadOnlyList<string> PickFiles(string title);
}

/// <inheritdoc />
public sealed class FilePicker : IFilePicker
{
    private const string Filter =
        "Common project files|*.cs;*.vb;*.aspx;*.ascx;*.config;*.csproj;*.sln;*.sql;*.bak;*.md;*.txt;*.docx;*.xlsx;*.pptx;*.pdf;*.vsdx;*.png;*.jpg;*.jpeg;*.svg;*.zip|All files|*.*";

    /// <inheritdoc />
    public IReadOnlyList<string> PickFiles(string title)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = title,
            Multiselect = true,
            CheckFileExists = true,
            Filter = Filter
        };

        var owner = System.Windows.Application.Current?.MainWindow;
        var accepted = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        return accepted == true ? dialog.FileNames : Array.Empty<string>();
    }
}

/// <summary>
/// Recently used locations (FR-INP-02). Never holds credentials.
/// </summary>
/// <param name="RecentWorkspaces">Workspace folders, most recent first.</param>
/// <param name="RecentSourceFolders">Source code roots, most recent first.</param>
/// <param name="RecentServers">SQL Server names, most recent first.</param>
public sealed record UserPreferences(
    IReadOnlyList<string> RecentWorkspaces,
    IReadOnlyList<string> RecentSourceFolders,
    IReadOnlyList<string> RecentServers)
{
    /// <summary>Whether the mascot is shown in the application shell.</summary>
    public bool MascotVisible { get; init; } = true;

    /// <summary>Last selected AI provider profile ID.</summary>
    public string? LastProviderProfileId { get; init; }

    /// <summary>Last selected AI provider model tag.</summary>
    public string? LastProviderModelTag { get; init; }

    /// <summary>Last selected processing mode (LocalOnly or CloudAllowed).</summary>
    public string? LastProcessingMode { get; init; }

    /// <summary>Last selected data classification (Confidential or Synthetic).</summary>
    public string? LastDataClassification { get; init; }

    /// <summary>Whether cloud consent was last accepted.</summary>
    public bool LastCloudConsentAccepted { get; init; }

    /// <summary>Whether replay-only mode was last enabled.</summary>
    public bool LastIsReplayOnly { get; init; }
}

/// <summary>
/// Stores recent locations outside the workspace so the next session can offer them (FR-INP-02).
/// </summary>
public interface IUserPreferencesStore
{
    /// <summary>Gets the file the preferences are stored in.</summary>
    string PreferencesPath { get; }

    /// <summary>Loads the stored preferences.</summary>
    /// <returns>The stored preferences, or empty lists when none exist.</returns>
    UserPreferences Load();

    /// <summary>Records a workspace folder as most recently used.</summary>
    /// <param name="path">Workspace folder.</param>
    /// <returns>The updated preferences.</returns>
    UserPreferences RememberWorkspace(string path);

    /// <summary>Records a source folder as most recently used.</summary>
    /// <param name="path">Source code root.</param>
    /// <returns>The updated preferences.</returns>
    UserPreferences RememberSourceFolder(string path);

    /// <summary>Records a SQL Server name as most recently used.</summary>
    /// <param name="server">Server name.</param>
    /// <returns>The updated preferences.</returns>
    UserPreferences RememberServer(string server);

    /// <summary>Stores the mascot visibility preference.</summary>
    UserPreferences SetMascotVisible(bool visible);

    /// <summary>Stores the last selected AI provider and privacy preferences.</summary>
    UserPreferences SetAiPreferences(
        string? providerProfileId,
        string? providerModelTag,
        string? processingMode,
        string? dataClassification,
        bool cloudConsentAccepted,
        bool isReplayOnly) => Load();
}

/// <summary>
/// JSON-backed preferences store.
/// </summary>
public sealed class JsonUserPreferencesStore : IUserPreferencesStore
{
    /// <summary>Maximum number of entries kept per list.</summary>
    public const int MaxEntries = 8;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _path;

    /// <summary>
    /// Initializes the store.
    /// </summary>
    /// <param name="directory">Optional directory override; defaults to the per-user local application data folder.</param>
    /// <param name="identity">Product identity, used for the folder name.</param>
    public JsonUserPreferencesStore(string? directory, IProductIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);

        var root = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            identity.Name);

        _path = Path.Combine(root, "preferences.json");
    }

    /// <inheritdoc />
    public string PreferencesPath => _path;

    /// <inheritdoc />
    public UserPreferences Load()
    {
        if (!File.Exists(_path))
        {
            return new UserPreferences(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        }

        try
        {
            var stored = JsonSerializer.Deserialize<UserPreferences>(File.ReadAllText(_path), JsonOptions);
            return stored is null
                ? new UserPreferences(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>())
                : stored;
        }
        catch (JsonException)
        {
            return new UserPreferences(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        }
        catch (IOException)
        {
            return new UserPreferences(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        }
    }

    /// <inheritdoc />
    public UserPreferences RememberWorkspace(string path)
    {
        var current = Load();
        var updated = current with { RecentWorkspaces = Push(current.RecentWorkspaces, path) };
        Save(updated);
        return updated;
    }

    /// <inheritdoc />
    public UserPreferences RememberSourceFolder(string path)
    {
        var current = Load();
        var updated = current with { RecentSourceFolders = Push(current.RecentSourceFolders, path) };
        Save(updated);
        return updated;
    }

    /// <inheritdoc />
    public UserPreferences RememberServer(string server)
    {
        var current = Load();
        var updated = current with { RecentServers = Push(current.RecentServers, server) };
        Save(updated);
        return updated;
    }

    /// <inheritdoc />
    public UserPreferences SetMascotVisible(bool visible)
    {
        var updated = Load() with { MascotVisible = visible };
        Save(updated);
        return updated;
    }

    /// <inheritdoc />
    public UserPreferences SetAiPreferences(
        string? providerProfileId,
        string? providerModelTag,
        string? processingMode,
        string? dataClassification,
        bool cloudConsentAccepted,
        bool isReplayOnly)
    {
        var updated = Load() with
        {
            LastProviderProfileId = providerProfileId,
            LastProviderModelTag = providerModelTag,
            LastProcessingMode = processingMode,
            LastDataClassification = dataClassification,
            LastCloudConsentAccepted = cloudConsentAccepted,
            LastIsReplayOnly = isReplayOnly
        };
        Save(updated);
        return updated;
    }

    private static IReadOnlyList<string> Push(IReadOnlyList<string> existing, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return existing;
        }

        var trimmed = value.Trim();
        var result = new List<string> { trimmed };
        result.AddRange(existing.Where(item => !string.Equals(item, trimmed, StringComparison.OrdinalIgnoreCase)));
        return result.Count > MaxEntries ? result.Take(MaxEntries).ToList() : result;
    }

    private void Save(UserPreferences preferences)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_path, JsonSerializer.Serialize(preferences, JsonOptions));
    }
}

/// <summary>
/// Progress reported while scanning a source folder.
/// </summary>
/// <param name="Message">Plain-English description of the current step.</param>
public sealed record InventoryScanProgress(string Message);

/// <summary>
/// Runs the read-only source inventory off the UI thread (FR-INP-03, FR-INP-08, UI-04).
/// </summary>
public interface ICodeInventoryService
{
    /// <summary>
    /// Scans a source root.
    /// </summary>
    /// <param name="sourceRoot">Folder to scan. It is never written to.</param>
    /// <param name="progress">Optional progress receiver.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The inventory.</returns>
    Task<SourceInventory> ScanAsync(string sourceRoot, IProgress<InventoryScanProgress>? progress, CancellationToken cancellationToken);
}

/// <inheritdoc />
public sealed class CodeInventoryService : ICodeInventoryService
{
    /// <inheritdoc />
    public Task<SourceInventory> ScanAsync(string sourceRoot, IProgress<InventoryScanProgress>? progress, CancellationToken cancellationToken)
    {
        return Task.Run(
            async () =>
            {
                progress?.Report(new InventoryScanProgress("Reading solutions and projects"));
                return await SourceInventoryScanner.ScanAsync(sourceRoot, null, cancellationToken).ConfigureAwait(false);
            },
            cancellationToken);
    }
}
