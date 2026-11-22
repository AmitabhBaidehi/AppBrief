using System.Runtime.CompilerServices;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.FactStore.Migrations;
using Microsoft.Data.Sqlite;

namespace AppBrief.FactStore.Storage;

/// <summary>
/// SQLite-backed persistent implementation of ICoverageLedger (FR-FACT-05, FR-COV-01, FR-COV-02, FR-COV-03).
/// Records coverage status, unsupported/unresolved constructs, reasons, and provides guaranteed strict summary statistics.
/// </summary>
public sealed class SqliteCoverageLedger : ICoverageLedger, IAsyncDisposable
{
    private readonly string _connectionString;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private SqliteConnection? _connection;
    private bool _initialized;

    public SqliteCoverageLedger(string dbPathOrConnectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dbPathOrConnectionString);

        _connectionString = dbPathOrConnectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
            ? dbPathOrConnectionString
            : $"Data Source={Path.GetFullPath(dbPathOrConnectionString)}";
    }

    public async ValueTask InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized) return;

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_initialized) return;

            _connection = new SqliteConnection(_connectionString);
            await _connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            using (var pragmaCmd = _connection.CreateCommand())
            {
                pragmaCmd.CommandText = """
                    PRAGMA journal_mode = DELETE;
                    PRAGMA synchronous = FULL;
                    PRAGMA foreign_keys = ON;
                    """;
                await pragmaCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            // Ensure coverage_entries table exists independently without altering core FactStore migrations
            using (var cmd = _connection.CreateCommand())
            {
                cmd.CommandText = """
                    CREATE TABLE IF NOT EXISTS coverage_entries (
                        item_identifier TEXT NOT NULL PRIMARY KEY,
                        item_type TEXT NOT NULL,
                        status TEXT NOT NULL,
                        reason TEXT,
                        related_entity_id TEXT,
                        created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now'))
                    );

                    CREATE INDEX IF NOT EXISTS ix_coverage_entries_status ON coverage_entries (status);
                    CREATE INDEX IF NOT EXISTS ix_coverage_entries_type ON coverage_entries (item_type);
                    """;
                await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            _initialized = true;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async ValueTask EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (!_initialized)
        {
            await InitializeAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async ValueTask RecordEntryAsync(CoverageEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentException.ThrowIfNullOrWhiteSpace(entry.ItemIdentifier);

        await EnsureInitializedAsync(cancellationToken).ConfigureAwait(false);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = """
                INSERT INTO coverage_entries (item_identifier, item_type, status, reason, related_entity_id, created_at)
                VALUES (@id, @type, @status, @reason, @relatedId, strftime('%Y-%m-%dT%H:%M:%fZ', 'now'))
                ON CONFLICT(item_identifier) DO UPDATE SET
                    item_type = excluded.item_type,
                    status = excluded.status,
                    reason = excluded.reason,
                    related_entity_id = excluded.related_entity_id,
                    created_at = excluded.created_at;
                """;

            cmd.Parameters.AddWithValue("@id", entry.ItemIdentifier);
            cmd.Parameters.AddWithValue("@type", entry.ItemType);
            cmd.Parameters.AddWithValue("@status", entry.Status.ToString());
            cmd.Parameters.AddWithValue("@reason", (object?)entry.Reason ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@relatedId", (object?)entry.RelatedEntityId?.Value ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async IAsyncEnumerable<CoverageEntry> GetAllEntriesAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken).ConfigureAwait(false);

        var entries = new List<CoverageEntry>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = """
                SELECT item_identifier, item_type, status, reason, related_entity_id
                FROM coverage_entries
                ORDER BY item_identifier;
                """;

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var id = reader.GetString(0);
                var type = reader.GetString(1);
                var statusStr = reader.GetString(2);
                var status = Enum.Parse<CoverageItemStatus>(statusStr, ignoreCase: true);
                var reason = await reader.IsDBNullAsync(3, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(3);
                var relatedIdStr = await reader.IsDBNullAsync(4, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(4);
                var relatedId = relatedIdStr != null ? new EntityId(relatedIdStr) : (EntityId?)null;

                entries.Add(new CoverageEntry(id, type, status, reason, relatedId));
            }
        }
        finally
        {
            _lock.Release();
        }

        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return entry;
        }
    }

    public async ValueTask<CoverageSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken).ConfigureAwait(false);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = """
                SELECT status, COUNT(*) 
                FROM coverage_entries 
                GROUP BY status;
                """;

            int analyzed = 0;
            int skipped = 0;
            int failed = 0;
            int unsupported = 0;
            int unresolved = 0;

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var statusStr = reader.GetString(0);
                var count = reader.GetInt32(1);

                if (Enum.TryParse<CoverageItemStatus>(statusStr, ignoreCase: true, out var status))
                {
                    switch (status)
                    {
                        case CoverageItemStatus.Analyzed:
                            analyzed = count;
                            break;
                        case CoverageItemStatus.Skipped:
                            skipped = count;
                            break;
                        case CoverageItemStatus.Failed:
                            failed = count;
                            break;
                        case CoverageItemStatus.Unsupported:
                            unsupported = count;
                            break;
                        case CoverageItemStatus.Unresolved:
                            unresolved = count;
                            break;
                    }
                }
            }

            int total = analyzed + skipped + failed + unsupported + unresolved;

            // FR-COV-03: The platform shall not describe analysis as complete when relevant inputs or patterns were skipped, unsupported or unresolved.
            bool isComplete = total > 0 && skipped == 0 && failed == 0 && unsupported == 0 && unresolved == 0;

            string summaryText;
            if (total == 0)
            {
                summaryText = "Coverage ledger is empty. No items analyzed.";
            }
            else if (isComplete)
            {
                summaryText = $"Analysis complete: 100% verified ({analyzed} analyzed items).";
            }
            else
            {
                var gaps = new List<string>();
                if (unsupported > 0) gaps.Add($"{unsupported} unsupported");
                if (unresolved > 0) gaps.Add($"{unresolved} unresolved");
                if (failed > 0) gaps.Add($"{failed} failed");
                if (skipped > 0) gaps.Add($"{skipped} skipped");

                summaryText = $"Analysis partial ({analyzed}/{total} analyzed, {string.Join(", ", gaps)}).";
            }

            return new CoverageSummary(
                TotalItems: total,
                AnalyzedCount: analyzed,
                SkippedCount: skipped,
                FailedCount: failed,
                UnsupportedCount: unsupported,
                UnresolvedCount: unresolved,
                IsComplete: isComplete,
                SummaryText: summaryText);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_connection != null)
            {
                await _connection.DisposeAsync().ConfigureAwait(false);
                _connection = null;
            }
            _initialized = false;
        }
        finally
        {
            _lock.Release();
            _lock.Dispose();
        }
    }
}
