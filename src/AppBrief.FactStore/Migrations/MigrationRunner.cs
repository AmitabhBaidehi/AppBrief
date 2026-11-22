using Microsoft.Data.Sqlite;

namespace AppBrief.FactStore.Migrations;

/// <summary>
/// Forward-only transactional migration runner for the SQLite Fact Store.
/// Handles corruption diagnosis, integrity verification, and crash safety.
/// </summary>
public sealed class MigrationRunner
{
    /// <summary>
    /// Current latest schema version supported by this runner.
    /// </summary>
    public const int LatestVersion = 3;

    private readonly IReadOnlyList<ISchemaMigration> _migrations;

    public MigrationRunner(IEnumerable<ISchemaMigration>? migrations = null)
    {
        _migrations = migrations?.OrderBy(m => m.Version).ToList()
                      ?? new List<ISchemaMigration>
                      {
                          new Migration001_InitialSchema(),
                          new Migration002_ProvenanceAndRelationshipMetadata(),
                          new Migration003_RunStateStore()
                      };
    }

    /// <summary>
    /// Executes integrity check and upgrades the database schema to the latest version.
    /// </summary>
    public void Migrate(SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        // Verify SQLite integrity and diagnose corruption (FR-REC-03)
        VerifyDatabaseIntegrity(connection);

        // Ensure schema_version table exists
        EnsureSchemaVersionTable(connection);

        var currentVersion = GetCurrentVersion(connection);

        foreach (var migration in _migrations.Where(m => m.Version > currentVersion))
        {
            using var transaction = connection.BeginTransaction();
            try
            {
                migration.Upgrade(connection, transaction);

                using (var updateCmd = connection.CreateCommand())
                {
                    updateCmd.Transaction = transaction;
                    updateCmd.CommandText = """
                        INSERT INTO schema_version (version, description, applied_at)
                        VALUES (@version, @description, strftime('%Y-%m-%dT%H:%M:%fZ', 'now'));
                        """;
                    updateCmd.Parameters.AddWithValue("@version", migration.Version);
                    updateCmd.Parameters.AddWithValue("@description", migration.Description);
                    updateCmd.ExecuteNonQuery();
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }

    public static void VerifyDatabaseIntegrity(SqliteConnection connection)
    {
        try
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check(1);";
            var result = cmd.ExecuteScalar()?.ToString();

            if (result == null || !string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Fact Store database integrity check failed with status: '{result}'. " +
                    "What happened: The SQLite database file has suffered disk corruption, incomplete writes, or file truncation. " +
                    "What it affects: Fact Store queries cannot guarantee consistent data. " +
                    "What to do: Restore facts.db from a workspace backup or re-run the extraction pipeline to regenerate the database.");
            }
        }
        catch (SqliteException ex)
        {
            throw new InvalidOperationException(
                $"Corrupt or invalid SQLite database file in Fact Store: {ex.Message}. " +
                "What happened: The file is not a valid SQLite database or has become unreadable. " +
                "What it affects: Workspace facts cannot be loaded. " +
                "What to do: Remove or rename the corrupt facts.db file and restart AppBrief to re-extract facts from source code and database.", ex);
        }
    }

    private static void EnsureSchemaVersionTable(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS schema_version (
                version INTEGER PRIMARY KEY,
                description TEXT NOT NULL,
                applied_at TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public static int GetCurrentVersion(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(MAX(version), 0) FROM schema_version;";
        var val = cmd.ExecuteScalar();
        return val == null || val == DBNull.Value ? 0 : Convert.ToInt32(val, System.Globalization.CultureInfo.InvariantCulture);
    }
}
