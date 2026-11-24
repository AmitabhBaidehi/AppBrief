using System.Text.Json;

namespace AppBrief.Core.Workspace;

/// <summary>
/// Classes a supplied file is sorted into (FR-INP-07).
/// </summary>
public enum SuppliedDocumentKind
{
    RequirementDocument,
    TestCases,
    FlowDiagram,
    DesignNote,
    Other
}

/// <summary>
/// One supplied document stored in the workspace.
/// </summary>
/// <param name="FileName">File name inside the supplied-documents folder.</param>
/// <param name="Kind">Detected class; the user can override it.</param>
/// <param name="SizeBytes">File size in bytes.</param>
/// <param name="AddedAtUtc">When the file was added.</param>
public sealed record SuppliedDocument(string FileName, SuppliedDocumentKind Kind, long SizeBytes, DateTimeOffset AddedAtUtc)
{
    /// <summary>Gets the class name shown to the user.</summary>
    public string KindLabel => Kind switch
    {
        SuppliedDocumentKind.RequirementDocument => "Requirement document",
        SuppliedDocumentKind.TestCases => "Test cases",
        SuppliedDocumentKind.FlowDiagram => "Flow diagram",
        SuppliedDocumentKind.DesignNote => "Design note",
        _ => "Other"
    };
}

/// <summary>
/// Stores up to 15 supplied documents in the workspace and classifies each one (FR-INP-06 storage,
/// FR-INP-07 classification, FR-DOC-10 source location). Source files are copied, never moved or written to.
/// </summary>
public sealed class SuppliedDocumentLibrary
{
    /// <summary>Workspace folder holding the copies.</summary>
    public const string FolderName = "supplied-documents";

    /// <summary>Maximum number of supplied documents per project (FR-INP-06).</summary>
    public const int MaxDocuments = 15;

    /// <summary>Maximum accepted single file size.</summary>
    public const long MaxFileBytes = 50L * 1024 * 1024;

    private const string ManifestFileName = "manifest.json";

    private static readonly string[] AcceptedExtensions =
    {
        ".md", ".txt", ".docx", ".xlsx", ".pptx", ".pdf", ".vsdx", ".png", ".jpg", ".jpeg"
    };

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes the library.
    /// </summary>
    /// <param name="timeProvider">Time provider for the added-at timestamp.</param>
    public SuppliedDocumentLibrary(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Gets the accepted file extensions (FR-INP-06).</summary>
    public static IReadOnlyList<string> SupportedExtensions => AcceptedExtensions;

    /// <summary>
    /// Lists the supplied documents stored in a workspace, in the order they were added.
    /// </summary>
    /// <param name="workspaceRoot">Project folder.</param>
    /// <returns>The stored documents; empty when none exist.</returns>
    public IReadOnlyList<SuppliedDocument> List(string workspaceRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);

        var manifestPath = Path.Combine(workspaceRoot, FolderName, ManifestFileName);
        if (!File.Exists(manifestPath))
        {
            return Array.Empty<SuppliedDocument>();
        }

        try
        {
            var entries = JsonSerializer.Deserialize<List<SuppliedDocument>>(File.ReadAllText(manifestPath), JsonOptions);
            return entries ?? new List<SuppliedDocument>();
        }
        catch (JsonException)
        {
            return Array.Empty<SuppliedDocument>();
        }
        catch (IOException)
        {
            return Array.Empty<SuppliedDocument>();
        }
    }

    /// <summary>
    /// Copies a file into the workspace and records its detected class.
    /// </summary>
    /// <param name="workspaceRoot">Project folder.</param>
    /// <param name="sourceFilePath">File chosen by the user. It is copied, never modified.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored document.</returns>
    public async Task<SuppliedDocument> AddAsync(string workspaceRoot, string sourceFilePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFilePath);

        var extension = Path.GetExtension(sourceFilePath);
        if (!AcceptedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"'{extension}' is not an accepted supplied-document type. Accepted types: {string.Join(", ", AcceptedExtensions)}.");
        }

        var file = new FileInfo(sourceFilePath);
        if (!file.Exists)
        {
            throw new FileNotFoundException("The chosen supplied document could not be found.", sourceFilePath);
        }

        if (file.Length > MaxFileBytes)
        {
            throw new InvalidOperationException(
                $"The file is larger than {MaxFileBytes / (1024 * 1024)} MB. What to do: add a smaller file or split it.");
        }

        var existing = List(workspaceRoot);
        if (existing.Count >= MaxDocuments)
        {
            throw new InvalidOperationException(
                $"A project can hold at most {MaxDocuments} supplied documents. What to do: remove one before adding another.");
        }

        var fileName = Path.GetFileName(sourceFilePath);
        if (existing.Any(d => string.Equals(d.FileName, fileName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"'{fileName}' is already supplied. What to do: remove the old copy first, or rename the new file.");
        }

        var folder = Path.Combine(workspaceRoot, FolderName);
        Directory.CreateDirectory(folder);

        var destination = Path.Combine(folder, fileName);
        await using (var source = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read))
        await using (var target = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
        }

        var document = new SuppliedDocument(fileName, Classify(fileName), file.Length, _timeProvider.GetUtcNow());
        var updated = existing.Concat(new[] { document }).ToList();
        SaveManifest(workspaceRoot, updated);

        return document;
    }

    /// <summary>
    /// Removes a supplied document and its stored copy.
    /// </summary>
    /// <param name="workspaceRoot">Project folder.</param>
    /// <param name="fileName">Stored file name.</param>
    public void Remove(string workspaceRoot, string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var existing = List(workspaceRoot);
        var updated = existing.Where(d => !string.Equals(d.FileName, fileName, StringComparison.OrdinalIgnoreCase)).ToList();
        if (updated.Count == existing.Count)
        {
            return;
        }

        SaveManifest(workspaceRoot, updated);

        var path = Path.Combine(workspaceRoot, FolderName, fileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// Detects the class of a supplied file from its extension and name (FR-INP-07). The user can override
    /// the class, so this is a starting point, never a hard rule.
    /// </summary>
    /// <param name="fileName">File name.</param>
    /// <returns>The detected class.</returns>
    public static SuppliedDocumentKind Classify(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var extension = Path.GetExtension(fileName);
        var name = Path.GetFileNameWithoutExtension(fileName);

        if (ContainsAny(name, "test", "tc", "testcase", "test-case"))
        {
            return SuppliedDocumentKind.TestCases;
        }

        if (ContainsAny(name, "flow", "process", "diagram", "swimlane", "sequence"))
        {
            return SuppliedDocumentKind.FlowDiagram;
        }

        if (ContainsAny(name, "design", "note", "architecture", "decision"))
        {
            return SuppliedDocumentKind.DesignNote;
        }

        if (ContainsAny(name, "requirement", "spec", "srs", "manual", "guide", "user"))
        {
            return SuppliedDocumentKind.RequirementDocument;
        }

        return extension.ToUpperInvariant() switch
        {
            ".XLSX" => SuppliedDocumentKind.TestCases,
            ".VSDX" => SuppliedDocumentKind.FlowDiagram,
            ".PPTX" => SuppliedDocumentKind.DesignNote,
            ".PNG" or ".JPG" or ".JPEG" => SuppliedDocumentKind.FlowDiagram,
            ".MD" or ".TXT" or ".DOCX" or ".PDF" => SuppliedDocumentKind.RequirementDocument,
            _ => SuppliedDocumentKind.Other
        };
    }

    private static bool ContainsAny(string name, params string[] tokens)
    {
        foreach (var token in tokens)
        {
            if (name.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static void SaveManifest(string workspaceRoot, IReadOnlyList<SuppliedDocument> documents)
    {
        var folder = Path.Combine(workspaceRoot, FolderName);
        Directory.CreateDirectory(folder);

        var manifestPath = Path.Combine(folder, ManifestFileName);
        var tempPath = manifestPath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(documents, JsonOptions));
        File.Move(tempPath, manifestPath, overwrite: true);
    }
}
