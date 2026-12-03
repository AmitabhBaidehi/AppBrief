using System.Globalization;
using System.Text.Json;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Security;
using AppBrief.FactStore.Migrations;
using Microsoft.Data.Sqlite;

namespace AppBrief.FactStore.Storage;

/// <summary>
/// SQLite-backed persistent run state store (IRunStateStore) and workspace lock coordinator.
/// Enforces single active run per workspace, atomic status persistence, and idempotent unit tracking (NFR-REL-01, NFR-REL-04, FR-REC-02, SRS 18.8).
/// </summary>
public sealed class SqliteRunStateStore : IRunStateStore
{
    private readonly string _connectionString;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SqliteConnection? _connection;
    private bool _initialized;

    public SqliteRunStateStore(string dbPathOrConnectionString, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dbPathOrConnectionString);
        _timeProvider = timeProvider ?? TimeProvider.System;

        _connectionString = dbPathOrConnectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
            ? dbPathOrConnectionString
            : $"Data Source={Path.GetFullPath(dbPathOrConnectionString)};Pooling=False";
    }

    /// <summary>
    /// Initializes SQLite connection, sets crash-safe PRAGMAs, and executes MigrationRunner.
    /// </summary>
    public async ValueTask InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized) return;

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureInitializedUnlockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async ValueTask EnsureInitializedUnlockedAsync(CancellationToken cancellationToken)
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

        var migrationRunner = new MigrationRunner();
        migrationRunner.Migrate(_connection);

        _initialized = true;
    }

    public async ValueTask<IWorkspaceRunLock?> TryAcquireWorkspaceLockAsync(
        RunId runId,
        string workspaceRoot,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);
        await InitializeAsync(cancellationToken).ConfigureAwait(false);

        var fullWorkspace = Path.GetFullPath(workspaceRoot);
        var lockFilePath = Path.Combine(fullWorkspace, ".run.lock");

        FileStream stream;
        try
        {
            stream = new FileStream(
                lockFilePath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None,
                bufferSize: 1024,
                FileOptions.DeleteOnClose);

            using var writer = new StreamWriter(stream, leaveOpen: true);
            await writer.WriteLineAsync($"RunId: {runId.Value}").ConfigureAwait(false);
            await writer.WriteLineAsync($"AcquiredAtUtc: {_timeProvider.GetUtcNow():O}").ConfigureAwait(false);
            await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (IOException)
        {
            // Another process holds exclusive lock
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }

        return new FileWorkspaceRunLock(runId, fullWorkspace, stream, lockFilePath);
    }

    public async ValueTask SaveRunAsync(PersistedRun run, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(run);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureInitializedUnlockedAsync(cancellationToken).ConfigureAwait(false);

            const string sql = """
                INSERT INTO runs (id, plan_hash, plan_json, status, created_at, updated_at)
                VALUES (@id, @planHash, @planJson, @status, @createdAt, @updatedAt)
                ON CONFLICT(id) DO UPDATE SET
                    plan_hash = excluded.plan_hash,
                    plan_json = excluded.plan_json,
                    status = excluded.status,
                    updated_at = excluded.updated_at;
                """;

            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@id", run.RunId.Value);
            cmd.Parameters.AddWithValue("@planHash", run.PlanHash);
            cmd.Parameters.AddWithValue("@planJson", run.SerializedPlanJson);
            cmd.Parameters.AddWithValue("@status", run.Status.ToString());
            cmd.Parameters.AddWithValue("@createdAt", run.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("@updatedAt", run.UpdatedAtUtc.ToString("O", CultureInfo.InvariantCulture));

            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<PersistedRun?> GetRunAsync(RunId runId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureInitializedUnlockedAsync(cancellationToken).ConfigureAwait(false);

            const string sql = "SELECT id, plan_hash, plan_json, status, created_at, updated_at FROM runs WHERE id = @id;";
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@id", runId.Value);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            return new PersistedRun(
                new RunId(reader.GetString(0)),
                reader.GetString(1),
                reader.GetString(2),
                Enum.Parse<RunStatus>(reader.GetString(3)),
                DateTimeOffset.Parse(reader.GetString(4), CultureInfo.InvariantCulture),
                DateTimeOffset.Parse(reader.GetString(5), CultureInfo.InvariantCulture));
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<IReadOnlyList<PersistedRun>> GetRunsByStatusAsync(
        IEnumerable<RunStatus> statuses,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(statuses);
        var statusSet = statuses.ToHashSet();
        if (statusSet.Count == 0) return Array.Empty<PersistedRun>();

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureInitializedUnlockedAsync(cancellationToken).ConfigureAwait(false);

            const string sql = "SELECT id, plan_hash, plan_json, status, created_at, updated_at FROM runs ORDER BY updated_at DESC, id ASC;";

            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;

            var results = new List<PersistedRun>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var statusStr = reader.GetString(3);
                if (Enum.TryParse<RunStatus>(statusStr, out var status) && statusSet.Contains(status))
                {
                    results.Add(new PersistedRun(
                        new RunId(reader.GetString(0)),
                        reader.GetString(1),
                        reader.GetString(2),
                        status,
                        DateTimeOffset.Parse(reader.GetString(4), CultureInfo.InvariantCulture),
                        DateTimeOffset.Parse(reader.GetString(5), CultureInfo.InvariantCulture)));
                }
            }

            return results;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask SaveStepAsync(PersistedStep step, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(step);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureInitializedUnlockedAsync(cancellationToken).ConfigureAwait(false);

            const string sql = """
                INSERT INTO run_steps (run_id, step_id, status, started_at, finished_at, diagnostic)
                VALUES (@runId, @stepId, @status, @startedAt, @finishedAt, @diagnostic)
                ON CONFLICT(run_id, step_id) DO UPDATE SET
                    status = excluded.status,
                    started_at = COALESCE(excluded.started_at, run_steps.started_at),
                    finished_at = COALESCE(excluded.finished_at, run_steps.finished_at),
                    diagnostic = COALESCE(excluded.diagnostic, run_steps.diagnostic);
                """;

            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@runId", step.RunId.Value);
            cmd.Parameters.AddWithValue("@stepId", step.StepId.Value);
            cmd.Parameters.AddWithValue("@status", step.Status.ToString());
            cmd.Parameters.AddWithValue("@startedAt", (object?)step.StartedAtUtc?.ToString("O", CultureInfo.InvariantCulture) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@finishedAt", (object?)step.FinishedAtUtc?.ToString("O", CultureInfo.InvariantCulture) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@diagnostic", step.Diagnostic != null ? (object)SecretMasker.Mask(step.Diagnostic) : DBNull.Value);

            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<IReadOnlyList<PersistedStep>> GetStepsAsync(RunId runId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureInitializedUnlockedAsync(cancellationToken).ConfigureAwait(false);

            const string sql = "SELECT run_id, step_id, status, started_at, finished_at, diagnostic FROM run_steps WHERE run_id = @runId ORDER BY step_id ASC;";
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@runId", runId.Value);

            var list = new List<PersistedStep>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                list.Add(new PersistedStep(
                    new RunId(reader.GetString(0)),
                    new StepId(reader.GetString(1)),
                    Enum.Parse<StepStatus>(reader.GetString(2)),
                    await reader.IsDBNullAsync(3, cancellationToken).ConfigureAwait(false) ? null : DateTimeOffset.Parse(reader.GetString(3), CultureInfo.InvariantCulture),
                    await reader.IsDBNullAsync(4, cancellationToken).ConfigureAwait(false) ? null : DateTimeOffset.Parse(reader.GetString(4), CultureInfo.InvariantCulture),
                    await reader.IsDBNullAsync(5, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(5)));
            }

            return list;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask SaveUnitAsync(PersistedUnit unit, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(unit);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureInitializedUnlockedAsync(cancellationToken).ConfigureAwait(false);

            const string sql = """
                INSERT INTO run_units (run_id, step_id, unit_key, status, attempt, diagnostic, completed_at)
                VALUES (@runId, @stepId, @unitKey, @status, @attempt, @diagnostic, @completedAt)
                ON CONFLICT(run_id, step_id, unit_key) DO UPDATE SET
                    status = excluded.status,
                    attempt = excluded.attempt,
                    diagnostic = excluded.diagnostic,
                    completed_at = excluded.completed_at;
                """;

            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@runId", unit.RunId.Value);
            cmd.Parameters.AddWithValue("@stepId", unit.StepId.Value);
            cmd.Parameters.AddWithValue("@unitKey", unit.UnitKey);
            cmd.Parameters.AddWithValue("@status", unit.Status.ToString());
            cmd.Parameters.AddWithValue("@attempt", unit.Attempt);
            cmd.Parameters.AddWithValue("@diagnostic", unit.Diagnostic != null ? (object)SecretMasker.Mask(unit.Diagnostic) : DBNull.Value);
            cmd.Parameters.AddWithValue("@completedAt", (object?)unit.CompletedAtUtc?.ToString("O", CultureInfo.InvariantCulture) ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<IReadOnlyList<PersistedUnit>> GetUnitsAsync(
        RunId runId,
        StepId stepId,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureInitializedUnlockedAsync(cancellationToken).ConfigureAwait(false);

            const string sql = """
                SELECT run_id, step_id, unit_key, status, attempt, diagnostic, completed_at
                FROM run_units
                WHERE run_id = @runId AND step_id = @stepId
                ORDER BY unit_key ASC;
                """;

            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@runId", runId.Value);
            cmd.Parameters.AddWithValue("@stepId", stepId.Value);

            var list = new List<PersistedUnit>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                list.Add(new PersistedUnit(
                    new RunId(reader.GetString(0)),
                    new StepId(reader.GetString(1)),
                    reader.GetString(2),
                    Enum.Parse<WorkStatus>(reader.GetString(3)),
                    reader.GetInt32(4),
                    await reader.IsDBNullAsync(5, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(5),
                    await reader.IsDBNullAsync(6, cancellationToken).ConfigureAwait(false) ? null : DateTimeOffset.Parse(reader.GetString(6), CultureInfo.InvariantCulture)));
            }

            return list;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<IReadOnlyList<PersistedUnit>> GetAllUnitsAsync(RunId runId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureInitializedUnlockedAsync(cancellationToken).ConfigureAwait(false);

            const string sql = """
                SELECT run_id, step_id, unit_key, status, attempt, diagnostic, completed_at
                FROM run_units
                WHERE run_id = @runId
                ORDER BY step_id ASC, unit_key ASC;
                """;

            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@runId", runId.Value);

            var list = new List<PersistedUnit>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                list.Add(new PersistedUnit(
                    new RunId(reader.GetString(0)),
                    new StepId(reader.GetString(1)),
                    reader.GetString(2),
                    Enum.Parse<WorkStatus>(reader.GetString(3)),
                    reader.GetInt32(4),
                    await reader.IsDBNullAsync(5, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(5),
                    await reader.IsDBNullAsync(6, cancellationToken).ConfigureAwait(false) ? null : DateTimeOffset.Parse(reader.GetString(6), CultureInfo.InvariantCulture)));
            }

            return list;
        }
        finally
        {
            _gate.Release();
        }
    }

    private int _disposed;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _gate.Wait();
        try
        {
            _connection?.Dispose();
            _connection = null;
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_connection != null)
            {
                await _connection.DisposeAsync().ConfigureAwait(false);
                _connection = null;
            }
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }

    private sealed class FileWorkspaceRunLock : IWorkspaceRunLock
    {
        private FileStream? _stream;
        private readonly string _lockPath;

        public RunId RunId { get; }
        public string WorkspaceRoot { get; }

        public FileWorkspaceRunLock(RunId runId, string workspaceRoot, FileStream stream, string lockPath)
        {
            RunId = runId;
            WorkspaceRoot = workspaceRoot;
            _stream = stream;
            _lockPath = lockPath;
        }

        public void Dispose()
        {
            Release();
        }

        public ValueTask DisposeAsync()
        {
            Release();
            return ValueTask.CompletedTask;
        }

        private void Release()
        {
            if (_stream != null)
            {
                try
                {
                    _stream.Dispose();
                }
                finally
                {
                    _stream = null;
                    if (File.Exists(_lockPath))
                    {
                        try
                        {
                            File.Delete(_lockPath);
                        }
                        catch (IOException ex)
                        {
                            _ = ex.Message; // Ignore benign IO collision during lock cleanup
                        }
                        catch (UnauthorizedAccessException ex)
                        {
                            _ = ex.Message; // Ignore benign access race during lock cleanup
                        }
                    }
                }
            }
        }
    }
}
