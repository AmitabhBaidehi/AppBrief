namespace AppBrief.Extractors.Database.Connection;

/// <summary>
/// Failure categories for database connection errors (FR-SET-04, FR-INP-12).
/// </summary>
public enum ConnectionFailureCategory
{
    BadCredentials,
    ServerUnreachable,
    CertificateNotTrusted,
    PermissionMissing,
    Timeout,
    Unknown
}

/// <summary>
/// Diagnostic result of a SQL Server connection test (FR-INP-04, FR-SET-04).
/// </summary>
public sealed record ConnectionTestResult(
    bool IsSuccess,
    string? ServerVersion = null,
    string? ServerEdition = null,
    int? CompatibilityLevel = null,
    IReadOnlyList<string>? AccessibleDatabases = null,
    ConnectionFailureCategory? FailureCategory = null,
    string? ErrorMessage = null,
    string? ActionableFix = null);
