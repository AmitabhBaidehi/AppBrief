using System.Runtime.CompilerServices;
using AppBrief.Contracts.Coverage;
using Microsoft.Data.Sqlite;

namespace AppBrief.FactStore.Storage;

/// <summary>
/// SQLite-backed record of which section of which document mentions which entity (FR-FACT-05).
/// Idempotent: the primary key is the entity, document and section together.
/// </summary>
public sealed class SqliteEntityCoverageLedger : IEntityCoverageLedger, IAsyncDisposable
{
    private readonly string _connectionString;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private SqliteConnection? _connection;
    private bool _initialized;

    /// <summary>
    /// Initializes the ledger.
    /// </summary>
    /// <param name="dbPathOrConnectionString">SQLite database path or connection string.</param>
    public SqliteEntityCoverageLedger(string dbPathOrConnectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dbPathOrConnectionString);

        _connectionString = dbPathOrConnectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
            ? dbPathOrConnectionString
            : $"Data Source={Path.GetFullPath(dbPathOrConnectionString)}";
    }

    /// <summary>
    /// Creates the mentions table when it does not exist.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async ValueTask InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_initialized)
            {
                return;
            }

            _connection = new SqliteConnection(_connectionString);
            await _connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            using var cmd = _connection.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS entity_mentions (
                    entity_id TEXT NOT NULL,
                    document_number INTEGER NOT NULL,
                    section_title TEXT NOT NULL,
                    PRIMARY KEY (entity_id, document_number, section_title)
                );

                CREATE INDEX IF NOT EXISTS ix_entity_mentions_document ON entity_mentions (document_number);
                """;
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

            _initialized = true;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask RecordMentionsAsync(IEnumerable<EntityMention> mentions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mentions);
        await EnsureInitializedAsync(cancellationToken).ConfigureAwait(false);

        var items = mentions
            .Where(item => !string.IsNullOrWhiteSpace(item.EntityId) && !string.IsNullOrWhiteSpace(item.SectionTitle))
            .OrderBy(item => item.DocumentNumber)
            .ThenBy(item => item.SectionTitle, StringComparer.Ordinal)
            .ThenBy(item => item.EntityId, StringComparer.Ordinal)
            .ToList();

        if (items.Count == 0)
        {
            return;
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var transaction = (SqliteTransaction)await _connection!.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            foreach (var mention in items)
            {
                using var cmd = _connection.CreateCommand();
                cmd.Transaction = transaction;
                cmd.CommandText = """
                    INSERT INTO entity_mentions (entity_id, document_number, section_title)
                    VALUES (@entity, @document, @section)
                    ON CONFLICT(entity_id, document_number, section_title) DO NOTHING;
                    """;
                cmd.Parameters.AddWithValue("@entity", mention.EntityId);
                cmd.Parameters.AddWithValue("@document", mention.DocumentNumber);
                cmd.Parameters.AddWithValue("@section", mention.SectionTitle);
                await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<EntityMention> GetMentionsAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken).ConfigureAwait(false);

        var rows = new List<EntityMention>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = """
                SELECT entity_id, document_number, section_title
                FROM entity_mentions
                ORDER BY document_number, section_title, entity_id;
                """;

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                rows.Add(new EntityMention(reader.GetString(0), reader.GetInt32(1), reader.GetString(2)));
            }
        }
        finally
        {
            _lock.Release();
        }

        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return row;
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_connection is not null)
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

    private async ValueTask EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (!_initialized)
        {
            await InitializeAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
