namespace AppBrief.Contracts.Workspace;

/// <summary>
/// Class a supplied document is stored as (FR-INP-07). <see cref="UserManual"/> is a product-owner addition
/// beyond the five SRS classes.
/// </summary>
public enum SuppliedDocumentType
{
    Other,
    RequirementDocument,
    TestCases,
    FlowDiagram,
    DesignNote,
    UserManual
}

/// <summary>
/// One supplied document kept in the project (FR-INP-06).
/// </summary>
/// <param name="Id">Stable identifier used by the list and the UI.</param>
/// <param name="OriginalFileName">File name as the user supplied it.</param>
/// <param name="StoredRelativePath">Path of our copy, relative to the project folder.</param>
/// <param name="SizeBytes">File size in bytes.</param>
/// <param name="Type">Class chosen for the file; the user can change it.</param>
public sealed record SuppliedDocumentEntry(
    Guid Id,
    string OriginalFileName,
    string StoredRelativePath,
    long SizeBytes,
    SuppliedDocumentType Type);

/// <summary>
/// Display names for the supplied-document classes.
/// </summary>
public static class SuppliedDocumentTypes
{
    /// <summary>Gets the display name of a class.</summary>
    /// <param name="type">Class.</param>
    /// <returns>The name shown in the list.</returns>
    public static string Describe(SuppliedDocumentType type) => type switch
    {
        SuppliedDocumentType.RequirementDocument => "Requirement document",
        SuppliedDocumentType.TestCases => "Test cases",
        SuppliedDocumentType.FlowDiagram => "Flow diagram",
        SuppliedDocumentType.DesignNote => "Design note",
        SuppliedDocumentType.UserManual => "User manual",
        _ => "Other"
    };
}
