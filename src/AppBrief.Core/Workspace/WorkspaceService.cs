using System.Text.Json;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Workspace;

namespace AppBrief.Core.Workspace;

/// <summary>
/// Implements atomic workspace lifecycle and directory layout management (SRS Section 12, NFR-REL-01, NFR-MNT-05).
/// </summary>
public sealed class WorkspaceService : IWorkspaceService
{
    public const string ProjectFileName = "appbrief.json";
    public const string FactStoreFileName = "facts.db";
    public const string InputsDirName = "inputs";
    public const string CacheDirName = "cache";
    public const string OutputsDirName = "outputs";
    public const string LogsDirName = "logs";

    public const int SupportedFormatVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public int CurrentFormatVersion => SupportedFormatVersion;

    public WorkspaceLayout CreateWorkspace(
        string rootDirectory,
        string projectName,
        string? clientLabel = null,
        IEnumerable<string>? inputPaths = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var fullRoot = Path.GetFullPath(rootDirectory);
        var layout = ResolveLayout(fullRoot);

        // Ensure directories exist
        Directory.CreateDirectory(layout.RootDirectory);
        Directory.CreateDirectory(layout.InputsDirectory);
        Directory.CreateDirectory(layout.CacheDirectory);
        Directory.CreateDirectory(layout.OutputsDirectory);
        Directory.CreateDirectory(layout.LogsDirectory);

        var projectFile = new WorkspaceProjectFile(
            ProjectName: projectName.Trim(),
            FormatVersion: SupportedFormatVersion,
            ClientLabel: string.IsNullOrWhiteSpace(clientLabel) ? null : clientLabel.Trim(),
            InputPaths: inputPaths?.ToList() ?? new List<string>(),
            CreatedAtUtc: DateTimeOffset.UtcNow,
            LastOpenedAtUtc: DateTimeOffset.UtcNow,
            ProcessingPolicy: ProjectProcessingPolicy.Default
        );

        SaveProjectFile(fullRoot, projectFile);
        return layout;
    }

    public WorkspaceLayout OpenWorkspace(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        var fullRoot = Path.GetFullPath(rootDirectory);
        if (!Directory.Exists(fullRoot))
        {
            throw new DirectoryNotFoundException($"Workspace directory does not exist: '{fullRoot}'. What to do: Verify the workspace folder path and ensure it has not been moved or deleted.");
        }

        var projectFilePath = Path.Combine(fullRoot, ProjectFileName);
        if (!File.Exists(projectFilePath))
        {
            throw new FileNotFoundException($"Workspace project file '{ProjectFileName}' was not found in '{fullRoot}'. What happened: The folder is not a valid AppBrief workspace or the project file was removed. What to do: Select a valid AppBrief workspace folder or create a new workspace.", projectFilePath);
        }

        var project = ReadProjectFile(fullRoot);

        if (project.FormatVersion > SupportedFormatVersion)
        {
            throw new InvalidOperationException(
                $"Workspace format version {project.FormatVersion} is newer than supported format version {SupportedFormatVersion}. " +
                $"What happened: This workspace was created or updated with a newer version of AppBrief. " +
                $"What to do: Please update AppBrief to the latest version to open this workspace.");
        }

        var layout = ResolveLayout(fullRoot);

        // Ensure standard subdirectories exist
        Directory.CreateDirectory(layout.InputsDirectory);
        Directory.CreateDirectory(layout.CacheDirectory);
        Directory.CreateDirectory(layout.OutputsDirectory);
        Directory.CreateDirectory(layout.LogsDirectory);

        // Update LastOpenedAtUtc
        var updatedProject = project with { LastOpenedAtUtc = DateTimeOffset.UtcNow };
        SaveProjectFile(fullRoot, updatedProject);

        return layout;
    }

    public WorkspaceProjectFile ReadProjectFile(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        var fullRoot = Path.GetFullPath(rootDirectory);
        var projectFilePath = Path.Combine(fullRoot, ProjectFileName);

        if (!File.Exists(projectFilePath))
        {
            throw new FileNotFoundException($"Workspace project file '{ProjectFileName}' not found in '{fullRoot}'.", projectFilePath);
        }

        try
        {
            using var stream = File.OpenRead(projectFilePath);
            var projectFile = JsonSerializer.Deserialize<WorkspaceProjectFile>(stream, JsonOptions);
            if (projectFile == null)
            {
                throw new InvalidDataException($"Workspace project file '{projectFilePath}' contains empty or invalid JSON. What to do: Restore the project file from backup or recreate the workspace.");
            }
            return projectFile;
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(
                $"Workspace project file '{projectFilePath}' is corrupted or contains invalid JSON. What happened: {ex.Message}. What to do: Restore '{ProjectFileName}' from backup or recreate the workspace.", ex);
        }
    }

    public void SaveProjectFile(string rootDirectory, WorkspaceProjectFile projectFile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        ArgumentNullException.ThrowIfNull(projectFile);

        var fullRoot = Path.GetFullPath(rootDirectory);
        Directory.CreateDirectory(fullRoot);

        var targetPath = Path.Combine(fullRoot, ProjectFileName);
        var tempPath = Path.Combine(fullRoot, $"{ProjectFileName}.{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, projectFile, JsonOptions);
                stream.Flush(flushToDisk: true);
            }

            // Atomic file replacement
            File.Move(tempPath, targetPath, overwrite: true);
        }
        catch
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch (IOException)
                {
                    // Suppress IO failure on cleaning temporary file
                }
                catch (UnauthorizedAccessException)
                {
                    // Suppress permissions failure on cleaning temporary file
                }
            }
            throw;
        }
    }

    private static WorkspaceLayout ResolveLayout(string rootDirectory)
    {
        return new WorkspaceLayout(
            RootDirectory: rootDirectory,
            ProjectFilePath: Path.Combine(rootDirectory, ProjectFileName),
            FactStorePath: Path.Combine(rootDirectory, FactStoreFileName),
            InputsDirectory: Path.Combine(rootDirectory, InputsDirName),
            CacheDirectory: Path.Combine(rootDirectory, CacheDirName),
            OutputsDirectory: Path.Combine(rootDirectory, OutputsDirName),
            LogsDirectory: Path.Combine(rootDirectory, LogsDirName)
        );
    }
}
