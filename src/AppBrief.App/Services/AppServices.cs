using System.IO;
using System.Text.Json;
using AppBrief.Contracts.Configuration;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Scanning;

namespace AppBrief.App.Services;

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
        "Supported documents|*.md;*.txt;*.docx;*.xlsx;*.pptx;*.pdf;*.vsdx;*.png;*.jpg;*.jpeg|All files|*.*";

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

        return dialog.ShowDialog() == true ? dialog.FileNames : Array.Empty<string>();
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
    IReadOnlyList<string> RecentServers);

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
