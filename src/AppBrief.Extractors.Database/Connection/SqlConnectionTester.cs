using System.Data;
using AppBrief.Core.Security;
using Microsoft.Data.SqlClient;

namespace AppBrief.Extractors.Database.Connection;

/// <summary>
/// Service providing SQL Server connection testing and database discovery (FR-INP-04, FR-SET-04, FR-INP-12).
/// </summary>
public sealed class SqlConnectionTester
{
    private readonly TimeProvider _timeProvider;

    public SqlConnectionTester(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Tests connectivity to the target database and retrieves server metadata and database list (FR-INP-04).
    /// </summary>
    public async ValueTask<ConnectionTestResult> TestConnectionAsync(
        SqlConnectionOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var connString = options.BuildConnectionString();
        await using var conn = new SqlConnection(connString);

        try
        {
            await conn.OpenAsync(cancellationToken).ConfigureAwait(false);

            // 1. Query server version, edition, compatibility level
            string? version = null;
            string? edition = null;
            int? compatLevel = null;

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandTimeout = options.CommandTimeoutSeconds;
                cmd.CommandText = @"
SELECT 
    CAST(SERVERPROPERTY('ProductVersion') AS NVARCHAR(128)) AS ProductVersion,
    CAST(SERVERPROPERTY('Edition') AS NVARCHAR(128)) AS Edition,
    compatibility_level
FROM sys.databases
WHERE name = DB_NAME();";

                using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    version = await reader.IsDBNullAsync(0, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(0);
                    edition = await reader.IsDBNullAsync(1, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(1);
                    compatLevel = await reader.IsDBNullAsync(2, cancellationToken).ConfigureAwait(false) ? null : Convert.ToInt32(reader.GetValue(2), System.Globalization.CultureInfo.InvariantCulture);
                }
            }

            // 2. Query accessible databases list
            var accessibleDatabases = new List<string>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandTimeout = options.CommandTimeoutSeconds;
                cmd.CommandText = @"
SELECT name 
FROM sys.databases 
WHERE HAS_DBACCESS(name) = 1 AND state_desc = 'ONLINE'
ORDER BY name;";

                using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    accessibleDatabases.Add(reader.GetString(0));
                }
            }

            return new ConnectionTestResult(
                IsSuccess: true,
                ServerVersion: version,
                ServerEdition: edition,
                CompatibilityLevel: compatLevel,
                AccessibleDatabases: accessibleDatabases);
        }
        catch (SqlException ex)
        {
            var (category, fix) = SqlErrorClassifier.Classify(ex);
            var maskedMessage = SecretMasker.Mask(ex.Message);

            return new ConnectionTestResult(
                IsSuccess: false,
                FailureCategory: category,
                ErrorMessage: maskedMessage,
                ActionableFix: fix);
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            return new ConnectionTestResult(
                IsSuccess: false,
                FailureCategory: ConnectionFailureCategory.Timeout,
                ErrorMessage: "Connection attempt timed out or was cancelled.",
                ActionableFix: "Check network connectivity and verify server responsiveness.");
        }
        catch (System.IO.IOException ex)
        {
            return new ConnectionTestResult(
                IsSuccess: false,
                FailureCategory: ConnectionFailureCategory.ServerUnreachable,
                ErrorMessage: SecretMasker.Mask(ex.Message),
                ActionableFix: "Check network connectivity and verify server responsiveness.");
        }
    }
}
