using AppBrief.Contracts.Generation;

namespace AppBrief.Contracts.Workspace;

/// <summary>
/// Workspace project definition stored in the project manifest file (appbrief.json).
/// </summary>
/// <param name="ProjectName">Name of the analysis project.</param>
/// <param name="FormatVersion">Workspace format version.</param>
/// <param name="ClientLabel">Optional client or application label.</param>
/// <param name="InputPaths">Configured input paths for analysis.</param>
/// <param name="CreatedAtUtc">Creation timestamp in UTC.</param>
/// <param name="LastOpenedAtUtc">Last opened timestamp in UTC.</param>
public sealed record WorkspaceProjectFile(
    string ProjectName,
    int FormatVersion,
    string? ClientLabel = null,
    IReadOnlyList<string>? InputPaths = null,
    DateTimeOffset? CreatedAtUtc = null,
    DateTimeOffset? LastOpenedAtUtc = null,
    IReadOnlyList<SuppliedDocumentEntry>? SuppliedDocuments = null,
    ProjectProcessingPolicy? ProcessingPolicy = null,
    string? ProviderProfileId = null,
    string? ProviderModelTag = null,
    bool AiReplayOnly = false,
    string? DatabaseServer = null,
    string? DatabaseName = null,
    string? DatabaseAuthMode = null,
    bool DatabaseTrustServerCertificate = false);

/// <summary>
/// Resolved paths within an initialized or opened workspace folder layout (SRS Section 12).
/// </summary>
/// <param name="RootDirectory">Workspace root folder.</param>
/// <param name="ProjectFilePath">Absolute path to appbrief.json.</param>
/// <param name="FactStorePath">Absolute path to facts.db (SQLite database).</param>
/// <param name="InputsDirectory">Directory holding copies of supplied documents.</param>
/// <param name="CacheDirectory">Directory holding caches keyed by input hashes.</param>
/// <param name="OutputsDirectory">Directory holding generated documents and diagrams.</param>
/// <param name="LogsDirectory">Directory holding execution and diagnostic logs.</param>
public sealed record WorkspaceLayout(
    string RootDirectory,
    string ProjectFilePath,
    string FactStorePath,
    string InputsDirectory,
    string CacheDirectory,
    string OutputsDirectory,
    string LogsDirectory);

/// <summary>
/// Service contract for managing workspace lifecycles, project configuration, and directory layouts.
/// </summary>
public interface IWorkspaceService
{
    /// <summary>
    /// Supported workspace format version by this runtime.
    /// </summary>
    int CurrentFormatVersion { get; }

    /// <summary>
    /// Creates and initializes a new versioned workspace at the specified target directory.
    /// </summary>
    WorkspaceLayout CreateWorkspace(string rootDirectory, string projectName, string? clientLabel = null, IEnumerable<string>? inputPaths = null);

    /// <summary>
    /// Opens and validates an existing workspace directory.
    /// </summary>
    WorkspaceLayout OpenWorkspace(string rootDirectory);

    /// <summary>
    /// Reads the workspace project file (appbrief.json).
    /// </summary>
    WorkspaceProjectFile ReadProjectFile(string rootDirectory);

    /// <summary>
    /// Atomically updates the workspace project file.
    /// </summary>
    void SaveProjectFile(string rootDirectory, WorkspaceProjectFile projectFile);
}
