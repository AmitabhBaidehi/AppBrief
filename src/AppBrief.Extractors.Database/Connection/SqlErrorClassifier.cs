namespace AppBrief.Extractors.Database.Connection;

/// <summary>
/// Maps SQL Server error numbers, messages, and states to actionable diagnostic failure categories (FR-INP-12, FR-SET-04).
/// </summary>
public static class SqlErrorClassifier
{
    public static (ConnectionFailureCategory Category, string Fix) Classify(Microsoft.Data.SqlClient.SqlException ex)
    {
        ArgumentNullException.ThrowIfNull(ex);
        return Classify(ex.Number, ex.Message);
    }

    public static (ConnectionFailureCategory Category, string Fix) Classify(int errorNumber, string? message)
    {
        var msg = message ?? string.Empty;

        return errorNumber switch
        {
            18456 or 18452 => (
                ConnectionFailureCategory.BadCredentials,
                "Verify the username and password, or switch to Windows Authentication if integrated security is configured."),

            4060 => (
                ConnectionFailureCategory.PermissionMissing,
                "Verify the login has CONNECT permission to the specified database."),

            2 or 53 or 11001 or 17142 => (
                ConnectionFailureCategory.ServerUnreachable,
                "Check that the SQL Server instance is running, the host name/port is correct, and firewall rules allow SQL Server traffic."),

            -2 or -1 => (
                ConnectionFailureCategory.Timeout,
                "The server did not respond within the connection timeout window. Increase the connection timeout or inspect network latency."),

            229 or 297 => (
                ConnectionFailureCategory.PermissionMissing,
                "Grant CONNECT and VIEW DEFINITION permissions on the database to the designated user."),

            _ when msg.Contains("certificate", StringComparison.OrdinalIgnoreCase) ||
                   msg.Contains("SSL", StringComparison.OrdinalIgnoreCase) ||
                   msg.Contains("trust", StringComparison.OrdinalIgnoreCase) => (
                ConnectionFailureCategory.CertificateNotTrusted,
                "Enable 'Trust Server Certificate' option for development/self-signed certificates, or install the certificate into the Windows Certificate Store."),

            _ => (
                ConnectionFailureCategory.Unknown,
                "Verify connection settings and ensure the target SQL Server is operational.")
        };
    }
}
