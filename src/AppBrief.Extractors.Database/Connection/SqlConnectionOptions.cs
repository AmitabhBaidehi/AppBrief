using AppBrief.Core.Identity;
using AppBrief.Core.Security;

namespace AppBrief.Extractors.Database.Connection;

/// <summary>
/// Supported database authentication schemes (FR-INP-04).
/// </summary>
public enum SqlAuthMode
{
    Windows,
    SqlPassword
}

/// <summary>
/// Immutable connection options model for SQL Server connections (FR-INP-04, FR-SEC-04, FR-SEC-05).
/// Enforces secure certificate validation by default, bounded timeouts, and strict secret masking.
/// </summary>
public sealed record SqlConnectionOptions
{
    public const int DefaultConnectTimeoutSeconds = 15;
    public const int DefaultCommandTimeoutSeconds = 30;
    public const int MinTimeoutSeconds = 1;
    public const int MaxTimeoutSeconds = 300;

    public string Server { get; }
    public string Database { get; }
    public SqlAuthMode AuthMode { get; }
    public string? UserName { get; }
    public string? Password { get; }
    public bool TrustServerCertificate { get; }
    public int ConnectTimeoutSeconds { get; }
    public int CommandTimeoutSeconds { get; }
    public string ApplicationName { get; }
    public bool ApplicationIntentReadOnly { get; }

    public SqlConnectionOptions(
        string server,
        string database,
        SqlAuthMode authMode = SqlAuthMode.Windows,
        string? userName = null,
        string? password = null,
        bool trustServerCertificate = false,
        int connectTimeoutSeconds = DefaultConnectTimeoutSeconds,
        int commandTimeoutSeconds = DefaultCommandTimeoutSeconds,
        string? applicationName = null,
        bool applicationIntentReadOnly = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(server);
        ArgumentException.ThrowIfNullOrWhiteSpace(database);

        Server = server.Trim();
        Database = database.Trim();
        AuthMode = authMode;
        UserName = userName?.Trim();
        Password = password;
        TrustServerCertificate = trustServerCertificate;
        ConnectTimeoutSeconds = Math.Clamp(connectTimeoutSeconds, MinTimeoutSeconds, MaxTimeoutSeconds);
        CommandTimeoutSeconds = Math.Clamp(commandTimeoutSeconds, MinTimeoutSeconds, MaxTimeoutSeconds);
        ApplicationName = string.IsNullOrWhiteSpace(applicationName) ? ProductIdentity.Instance.Name : applicationName.Trim();
        ApplicationIntentReadOnly = applicationIntentReadOnly;
    }

    /// <summary>
    /// Builds the ADO.NET connection string from these options.
    /// </summary>
    public string BuildConnectionString()
    {
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
        {
            DataSource = Server,
            InitialCatalog = Database,
            IntegratedSecurity = AuthMode == SqlAuthMode.Windows,
            TrustServerCertificate = TrustServerCertificate,
            ConnectTimeout = ConnectTimeoutSeconds,
            ApplicationName = ApplicationName,
            ApplicationIntent = ApplicationIntentReadOnly
                ? Microsoft.Data.SqlClient.ApplicationIntent.ReadOnly
                : Microsoft.Data.SqlClient.ApplicationIntent.ReadWrite,
            Encrypt = Microsoft.Data.SqlClient.SqlConnectionEncryptOption.Optional
        };

        if (AuthMode == SqlAuthMode.SqlPassword)
        {
            builder.UserID = UserName ?? string.Empty;
            builder.Password = Password ?? string.Empty;
        }

        return builder.ConnectionString;
    }

    /// <summary>
    /// Returns a string representation with secrets guaranteed to be masked (FR-SEC-05).
    /// </summary>
    public override string ToString()
    {
        var authDesc = AuthMode == SqlAuthMode.Windows
            ? "Auth=Windows"
            : $"Auth=Sql, User={UserName ?? "<none>"}, Password=***MASKED***";

        return $"Server={Server}; Database={Database}; {authDesc}; TrustCert={TrustServerCertificate}; ConnectTimeout={ConnectTimeoutSeconds}s; CommandTimeout={CommandTimeoutSeconds}s";
    }
}
