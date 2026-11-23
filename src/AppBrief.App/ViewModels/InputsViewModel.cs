using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Workspace;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Database.Connection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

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

    private readonly TimeProvider _timeProvider;

    private CancellationTokenSource? _scanCancellation;
    private object? _activeScan;
    private ITimer? _saveTimer;
    private bool _savePending;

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

    /// <summary>
    /// Initializes the Inputs view model.
    /// </summary>
    /// <param name="workspace">Workspace service.</param>
    /// <param name="folderPicker">Folder picker.</param>
    /// <param name="preferences">Recent location store.</param>
    /// <param name="inventoryService">Source inventory scanner.</param>
    /// <param name="connectionTester">SQL connection tester.</param>
    /// <param name="timeProvider">Time provider driving the auto-save delay.</param>
    public InputsViewModel(
        IWorkspaceService workspace,
        IFolderPicker folderPicker,
        IUserPreferencesStore preferences,
        ICodeInventoryService inventoryService,
        SqlConnectionTester connectionTester,
        TimeProvider? timeProvider = null)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _folderPicker = folderPicker ?? throw new ArgumentNullException(nameof(folderPicker));
        _preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
        _inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
        _connectionTester = connectionTester ?? throw new ArgumentNullException(nameof(connectionTester));
        _timeProvider = timeProvider ?? TimeProvider.System;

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

    /// <summary>Gets the databases reported by the last successful connection test.</summary>
    public ObservableCollection<string> Databases { get; } = new();

    /// <summary>Gets the current validation findings.</summary>
    public ObservableCollection<ValidationIssue> Issues { get; } = new();

    /// <summary>Gets a value indicating whether the last connection test succeeded.</summary>
    public bool HasValidDatabaseInput => ConnectionSucceeded && !string.IsNullOrWhiteSpace(SelectedDatabase);

    /// <summary>Gets a value indicating whether a source folder was inventoried successfully.</summary>
    public bool HasValidCodeInput => !string.IsNullOrWhiteSpace(SourceRoot) && Directory.Exists(SourceRoot) && IsReadable(SourceRoot);

    /// <summary>Gets a value indicating whether a run could start from the current inputs.</summary>
    public bool CanRun => HasValidCodeInput || HasValidDatabaseInput;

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
            var layout = _workspace.CreateWorkspace(WorkspaceFolder, ProjectName, ClientLabel, InputPaths());
            WorkspaceFolder = layout.RootDirectory;
            RememberProjectFolder(layout.RootDirectory);
            HasProject = true;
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
    /// Opens an existing project (FR-INP-11).
    /// </summary>
    [RelayCommand]
    public void OpenProject()
    {
        if (string.IsNullOrWhiteSpace(WorkspaceFolder))
        {
            ProjectStatusText = "✖ Choose the project folder to open first.";
            return;
        }

        try
        {
            FlushAutoSave();
            var layout = _workspace.OpenWorkspace(WorkspaceFolder);
            var project = _workspace.ReadProjectFile(layout.RootDirectory);

            ProjectName = project.ProjectName;
            ClientLabel = project.ClientLabel ?? string.Empty;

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
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException)
        {
            ProjectStatusText = $"✖ The project could not be opened: {ex.Message}";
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
                Databases.Clear();
                foreach (var name in result.AccessibleDatabases ?? Array.Empty<string>())
                {
                    Databases.Add(name);
                }

                SelectedDatabase = Databases.Count > 0 ? Databases[0] : null;
                ConnectionStatusText = $"✔ Connected. {Databases.Count} databases found.";
                RememberServer(Server);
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
        AutoSaveProject();
        RefreshValidation();
    }

    partial void OnSourceRootChanged(string value)
    {
        AutoSaveProject();
        RefreshValidation();
        StartScanIfPossible();
    }

    partial void OnServerChanged(string value) => RefreshValidation();

    partial void OnUserNameChanged(string value) => RefreshValidation();

    partial void OnPasswordChanged(string value) => RefreshValidation();

    partial void OnSelectedDatabaseChanged(string? value) => RefreshValidation();

    partial void OnAuthModeChanged(SqlAuthMode value)
    {
        OnPropertyChanged(nameof(IsWindowsAuth));
        OnPropertyChanged(nameof(IsSqlAuth));
        RefreshValidation();
    }

    partial void OnConnectionSucceededChanged(bool value) => RefreshValidation();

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
            _ => FlushAutoSave(),
            null,
            TimeSpan.FromMilliseconds(AutoSaveDelayMilliseconds),
            Timeout.InfiniteTimeSpan);
    }

    private void SaveProjectNow()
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
                LastOpenedAtUtc: DateTimeOffset.UtcNow);

            _workspace.SaveProjectFile(WorkspaceFolder, project);
            AutoSaveText = "Saved automatically";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            AutoSaveText = "Not saved: " + ex.Message;
        }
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
}
