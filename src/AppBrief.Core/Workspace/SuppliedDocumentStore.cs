using AppBrief.Contracts.Workspace;

namespace AppBrief.Core.Workspace;

/// <summary>
/// Outcome of adding one supplied document.
/// </summary>
/// <param name="Entry">The stored document, or null when the file was rejected.</param>
/// <param name="Message">Cause and fix when rejected; null on success.</param>
public sealed record SuppliedDocumentAddResult(SuppliedDocumentEntry? Entry, string? Message)
{
    /// <summary>Gets a value indicating whether the file was stored.</summary>
    public bool IsAccepted => Entry is not null;
}

/// <summary>
/// Stores supplied documents in the project's inputs folder (FR-INP-06, FR-INP-07). Source files are copied,
/// never moved or modified; a copy failure leaves no half-written file. Rejections are returned as data so the
/// screen can show a cause and a fix without exception text.
/// </summary>
public sealed class SuppliedDocumentStore
{
    /// <summary>Maximum number of supplied documents in one project (FR-INP-06).</summary>
    public const int MaxDocuments = 15;

    private static readonly string[] Accepted = { ".md", ".txt", ".docx", ".xlsx", ".pptx", ".pdf", ".vsdx", ".png", ".jpg" };

    private static readonly Dictionary<string, string> LegacyFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        [".doc"] = ".docx",
        [".vsd"] = ".vsdx",
        [".xls"] = ".xlsx",
        [".ppt"] = ".pptx"
    };

    /// <summary>Gets the accepted file extensions.</summary>
    public static IReadOnlyList<string> AcceptedExtensions => Accepted;

    /// <summary>
    /// Copies a file into the project's inputs folder.
    /// </summary>
    /// <param name="workspaceRoot">Project folder.</param>
    /// <param name="existing">Documents already stored, in add order.</param>
    /// <param name="sourcePath">File the user supplied.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Either the stored entry or the rejection message.</returns>
    public async Task<SuppliedDocumentAddResult> AddAsync(
        string workspaceRoot,
        IReadOnlyList<SuppliedDocumentEntry> existing,
        string sourcePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);

        if (existing.Count >= MaxDocuments)
        {
            return Rejected("A project can hold up to 15 documents. Remove one before adding another.");
        }

        var extension = Path.GetExtension(sourcePath);
        if (LegacyFormats.TryGetValue(extension, out var modern))
        {
            return Rejected($"Old format. Save it as {modern} and add it again.");
        }

        if (!Accepted.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return Rejected(
                "This file type is not accepted. Add md, txt, docx, xlsx, pptx, pdf, vsdx, png or jpg files.");
        }

        FileInfo source;
        try
        {
            source = new FileInfo(sourcePath);
        }
        catch (ArgumentException)
        {
            return Rejected("The file name is not valid. Choose the file again.");
        }

        if (!source.Exists)
        {
            return Rejected("The file could not be found. Choose it again.");
        }

        var fileName = source.Name;
        if (existing.Any(item => string.Equals(item.OriginalFileName, fileName, StringComparison.OrdinalIgnoreCase)
            && item.SizeBytes == source.Length))
        {
            return Rejected("Already added.");
        }

        var inputsDirectory = Path.Combine(workspaceRoot, WorkspaceService.InputsDirName);
        var storedName = UniqueName(inputsDirectory, fileName);
        var targetPath = Path.Combine(inputsDirectory, storedName);
        var tempPath = targetPath + ".tmp";

        try
        {
            Directory.CreateDirectory(inputsDirectory);

            await using (var input = new FileStream(source.FullName, FileMode.Open, FileAccess.Read, FileShare.Read))
            await using (var output = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await input.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempPath, targetPath);
        }
        catch (OperationCanceledException)
        {
            DeleteQuietly(tempPath);
            throw;
        }
        catch (IOException)
        {
            DeleteQuietly(tempPath);
            return Rejected("The file could not be copied. Check that the disk has space and the project folder can be written to.");
        }
        catch (UnauthorizedAccessException)
        {
            DeleteQuietly(tempPath);
            return Rejected("The file could not be copied. Choose a project folder you can write to, or check the file is not open in another program.");
        }

        var relativePath = Path.Combine(WorkspaceService.InputsDirName, storedName);
        var entry = new SuppliedDocumentEntry(Guid.NewGuid(), fileName, relativePath, source.Length, SuppliedDocumentType.Other);

        return new SuppliedDocumentAddResult(entry, null);
    }

    /// <summary>
    /// Deletes our copy of a supplied document. The original file the user chose is never touched.
    /// </summary>
    /// <param name="workspaceRoot">Project folder.</param>
    /// <param name="entry">Stored document.</param>
    /// <returns>True when a copy was deleted.</returns>
    public bool Remove(string workspaceRoot, SuppliedDocumentEntry entry)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);
        ArgumentNullException.ThrowIfNull(entry);

        var path = Path.Combine(workspaceRoot, entry.StoredRelativePath);
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            File.Delete(path);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Detects a starting class from the file name. This only seeds the dropdown; automatic classification is
    /// a later release, so the column is called Type and the user can change it.
    /// </summary>
    /// <param name="fileName">File name.</param>
    /// <returns>The starting class.</returns>
    public static SuppliedDocumentType SuggestType(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var name = Path.GetFileNameWithoutExtension(fileName);

        if (Contains(name, "test", "testcase", "test-case"))
        {
            return SuppliedDocumentType.TestCases;
        }

        if (Contains(name, "manual", "guide", "user"))
        {
            return SuppliedDocumentType.UserManual;
        }

        if (Contains(name, "flow", "process", "diagram", "swimlane"))
        {
            return SuppliedDocumentType.FlowDiagram;
        }

        if (Contains(name, "design", "note", "architecture", "decision"))
        {
            return SuppliedDocumentType.DesignNote;
        }

        if (Contains(name, "requirement", "spec", "srs"))
        {
            return SuppliedDocumentType.RequirementDocument;
        }

        return SuppliedDocumentType.Other;
    }

    private static bool Contains(string value, params string[] tokens) =>
        tokens.Any(token => value.Contains(token, StringComparison.OrdinalIgnoreCase));

    private static string UniqueName(string directory, string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var candidate = fileName;
        var index = 2;

        while (File.Exists(Path.Combine(directory, candidate)))
        {
            candidate = $"{name} ({index}){extension}";
            index++;
        }

        return candidate;
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // A leftover temporary file never blocks the add; the next add uses a fresh name.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above: the temporary file is not part of the project list.
        }
    }

    private static SuppliedDocumentAddResult Rejected(string message) => new(null, message);
}
