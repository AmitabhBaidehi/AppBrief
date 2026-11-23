using System.Collections.ObjectModel;
using System.IO;
using AppBrief.App.Services;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Workspace;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Database.Connection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>
/// A validation finding shown before a run (FR-INP-12, NFR-USA-02).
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
/// Inputs screen: project, source code, database and supplied documents (FR-INP-01 to FR-INP-04, FR-INP-11, FR-INP-12).
/// </summary>
public sealed partial class InputsViewModel : ObservableObject, IDisposable
{
    private readonly IWorkspaceService _workspace;
    private readonly IFolderPicker _folderPicker;
    private readonly IUserPreferencesStore _preferences;
    private readonly ICodeInventoryService _inventoryService;
    private readonly SqlConnectionTester _connectionTester;

    private CancellationTokenSource? _scanCancellation;

    [ObservableProperty]
    private string _projectName = string.Empty;

    [ObservableProperty]
    private string _clientLabel = string.Empty;

    [ObservableProperty]
    private string _workspaceFolder = string.Empty;

    [ObservableProperty]
    private string _projectStatusText = "No project yet. Create one to store the results.";

    [ObservableProperty]
    private string _sourceRoot = string.Empty;

    [ObservableProperty]
    private string _sourceCountsText = "No source folder scanned yet.";

    [ObservableProperty]
    private string _scanStatusText = "Not scanned.";

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private string _server = string.Empty;

    [ObservableProperty]
    private string _userName = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _trustServerCertificate;

    [ObservableProperty]
    private string _connectionStatusText = "Not tested.";

    [ObservableProperty]
    private bool _connectionFailed;

    [ObservableProperty]
    private bool _isTestingConnection;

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
    public InputsViewModel(
        IWorkspaceService workspace,
        IFolderPicker folderPicker,
        IUserPreferencesStore preferences,
        ICodeInventoryService inventoryService,
        SqlConnectionTester connectionTester)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _folderPicker = folderPicker ?? throw new ArgumentNullException(nameof(folderPicker));
        _preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
        _inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
        _connectionTester = connectionTester ?? throw new ArgumentNullException(nameof(connectionTester));

        var stored = preferences.Load();
        foreach (var item in stored.RecentWorkspaces)
        {
            RecentWorkspaces.Add(item);
        }

        foreach (var item in stored.RecentSourceFolders)
        {
            RecentSourceFolders.Add(item);
        }

        foreach (var item in stored.RecentServers)
        {
            RecentServers.Add(item);
        }

        RefreshValidation();
    }

    /// <summary>Gets the recently used workspace folders.</summary>
    public ObservableCollection<string> RecentWorkspaces { get; } = new();

    /// <summary>Gets the recently used source folders.</summary>
    public ObservableCollection<string> RecentSourceFolders { get; } = new();

    /// <summary>Gets the recently used SQL Server names.</summary>
    public ObservableCollection<string> RecentServers { get; } = new();

    /// <summary>Gets the databases reported by the last successful connection test.</summary>
    public ObservableCollection<string> Databases { get; } = new();

    /// <summary>Gets the current validation findings.</summary>
    public ObservableCollection<ValidationIssue> Issues { get; } = new();

    /// <summary>Gets a value indicating whether a source folder was inventoried successfully.</summary>
    public bool HasScannedInventory { get; private set; }

    /// <summary>Gets a value indicating whether the last connection test succeeded.</summary>
    public bool ConnectionSucceeded { get; private set; }

    /// <summary>Gets a value indicating whether at least one input is usable for a run.</summary>
    public bool HasValidCodeInput => !string.IsNullOrWhiteSpace(SourceRoot) && Directory.Exists(SourceRoot) && IsReadable(SourceRoot);

    /// <summary>Gets a value indicating whether the database input is usable for a run.</summary>
    public bool HasValidDatabaseInput => ConnectionSucceeded && !string.IsNullOrWhiteSpace(SelectedDatabase);

    /// <summary>Gets a value indicating whether a run could start from the current inputs.</summary>
    public bool CanRun => HasValidCodeInput || HasValidDatabaseInput;

    /// <summary>Gets a value indicating whether any validation finding blocks progress.</summary>
    public bool HasErrors => Issues.Any(issue => issue.IsError);

    /// <summary>Gets a one-line validation summary.</summary>
    public string ValidationSummary => Issues.Count == 0
        ? "✔ Inputs look complete."
        : Issues.Count == 1
            ? "▲ 1 finding to review."
            : $"▲ {Issues.Count} findings to review.";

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
    /// Chooses the workspace folder.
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
    /// Chooses the source code folder.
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
    /// Creates a new workspace project (FR-INP-01).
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
            RememberWorkspace(layout.RootDirectory);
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
    /// Opens an existing workspace project (FR-INP-11).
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

            RememberWorkspace(layout.RootDirectory);
            ProjectStatusText = $"✔ Opened {project.ProjectName} from {layout.RootDirectory}.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException)
        {
            ProjectStatusText = $"✖ The project could not be opened: {ex.Message}";
        }
    }

    /// <summary>
    /// Saves the current project settings (FR-INP-11). Credentials are never written.
    /// </summary>
    [RelayCommand]
    public void SaveProject()
    {
        if (string.IsNullOrWhiteSpace(WorkspaceFolder) || string.IsNullOrWhiteSpace(ProjectName))
        {
            ProjectStatusText = "✖ Enter a project name and choose where to save the results before saving.";
            return;
        }

        try
        {
            var existing = File.Exists(Path.Combine(WorkspaceFolder, WorkspaceService.ProjectFileName))
                ? _workspace.ReadProjectFile(WorkspaceFolder)
                : null;

            var project = new WorkspaceProjectFile(
                ProjectName: ProjectName.Trim(),
                FormatVersion: _workspace.CurrentFormatVersion,
                ClientLabel: string.IsNullOrWhiteSpace(ClientLabel) ? null : ClientLabel.Trim(),
                InputPaths: InputPaths(),
                CreatedAtUtc: existing?.CreatedAtUtc,
                LastOpenedAtUtc: DateTimeOffset.UtcNow);

            _workspace.SaveProjectFile(WorkspaceFolder, project);
            RememberWorkspace(WorkspaceFolder);
            var savedPath = Path.Combine(WorkspaceFolder, WorkspaceService.ProjectFileName);
            ProjectStatusText = $"✔ Saved to {savedPath}.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            ProjectStatusText = $"✖ The project could not be saved: {ex.Message}";
        }
    }

    /// <summary>
    /// Scans the source folder off the UI thread (FR-INP-03, UI-04).
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanScanSource))]
    public async Task ScanSourceAsync()
    {
        IsScanning = true;
        ScanStatusText = "… Scanning the source folder.";
        _scanCancellation = new CancellationTokenSource();

        try
        {
            var progress = new Progress<InventoryScanProgress>(item =>
            {
                if (IsScanning)
                {
                    ScanStatusText = $"… {item.Message}";
                }
            });
            var inventory = await _inventoryService
                .ScanAsync(SourceRoot, progress, _scanCancellation.Token)
                .ConfigureAwait(true);

            HasScannedInventory = true;
            SourceCountsText = Describe(inventory);
            ScanStatusText = $"✔ Scanned {inventory.TotalFiles} files in {inventory.Projects.Count} projects.";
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
            _scanCancellation.Dispose();
            _scanCancellation = null;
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

                SelectedDatabase ??= Databases.Count > 0 ? Databases[0] : null;
                ConnectionStatusText = $"✔ Connected to {result.ServerEdition} ({result.ServerVersion}). {Databases.Count} databases are accessible.";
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

    /// <summary>
    /// Recomputes validation findings, enabled states and the plan inputs (FR-INP-12).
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
            Issues.Add(new ValidationIssue("The results folder does not exist.", "Choose an existing folder, or create it and choose it again.", true));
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
                Issues.Add(new ValidationIssue("SQL Server authentication needs a password.", "Type the password. It is held in memory for this session only.", true));
            }
        }

        OnPropertyChanged(nameof(HasErrors));
        OnPropertyChanged(nameof(ValidationSummary));
        OnPropertyChanged(nameof(HasValidCodeInput));
        OnPropertyChanged(nameof(HasValidDatabaseInput));
        OnPropertyChanged(nameof(CanRun));
        OnPropertyChanged(nameof(CanScanSource));
        OnPropertyChanged(nameof(CanTestConnection));
        ScanSourceCommand.NotifyCanExecuteChanged();
        TestConnectionCommand.NotifyCanExecuteChanged();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _scanCancellation?.Dispose();
        _scanCancellation = null;
    }

    partial void OnProjectNameChanged(string value) => RefreshValidation();

    partial void OnWorkspaceFolderChanged(string value) => RefreshValidation();

    partial void OnSourceRootChanged(string value) => RefreshValidation();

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

    private static string Describe(SourceInventory inventory)
    {
        var frameworks = inventory.Projects
            .SelectMany(project => project.TargetFrameworks)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        var frameworkText = frameworks.Count == 0 ? "no target frameworks detected" : string.Join(", ", frameworks);
        return $"✔ {inventory.Projects.Count} projects · {inventory.TotalFiles} files · {inventory.TotalLinesOfCode:N0} lines · {frameworkText}";
    }

    private IReadOnlyList<string> InputPaths()
    {
        return string.IsNullOrWhiteSpace(SourceRoot)
            ? Array.Empty<string>()
            : new[] { SourceRoot };
    }

    private void RememberWorkspace(string path)
    {
        var stored = _preferences.RememberWorkspace(path);
        RecentWorkspaces.Clear();
        foreach (var item in stored.RecentWorkspaces)
        {
            RecentWorkspaces.Add(item);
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
