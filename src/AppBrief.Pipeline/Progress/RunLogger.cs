using System.Text.Json;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Security;

namespace AppBrief.Pipeline.Progress;

/// <summary>
/// Thread-safe, append-only JSON Lines run log saved to the workspace logs folder (FR-PRG-04, FR-SEC-05).
/// Enforces secret masking across all message payloads prior to serialization.
/// </summary>
public sealed class RunLogger : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    private readonly string _logFilePath;
    private readonly TimeProvider _timeProvider;
    private readonly FileStream _fileStream;
    private readonly StreamWriter _writer;
    private readonly List<RunLogEntry> _memoryBuffer = new();
    private readonly SemaphoreSlim _lock = new(1, 1);
    private long _sequenceNumber;

    public string LogFilePath => _logFilePath;

    public RunLogger(string logsDirectory, RunId runId, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logsDirectory);
        _timeProvider = timeProvider ?? TimeProvider.System;

        Directory.CreateDirectory(logsDirectory);
        _logFilePath = Path.Combine(logsDirectory, $"run_{runId.Value}.jsonl");

        _fileStream = new FileStream(_logFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        _writer = new StreamWriter(_fileStream, leaveOpen: true) { AutoFlush = true };
    }

    /// <summary>
    /// Appends a new entry to the run log with automatic secret masking.
    /// </summary>
    public async ValueTask<RunLogEntry> LogAsync(
        string stage,
        LogSeverity severity,
        string message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stage);
        ArgumentNullException.ThrowIfNull(message);

        var maskedMessage = SecretMasker.Mask(message);
        var entry = new RunLogEntry(
            Interlocked.Increment(ref _sequenceNumber),
            _timeProvider.GetUtcNow(),
            stage,
            severity,
            maskedMessage);

        var jsonLine = JsonSerializer.Serialize(entry, JsonOptions);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _memoryBuffer.Add(entry);
            await _writer.WriteLineAsync(jsonLine.AsMemory(), cancellationToken).ConfigureAwait(false);
            await _writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }

        return entry;
    }

    /// <summary>
    /// Queries memory-buffered log entries with optional stage and severity filters.
    /// </summary>
    public async ValueTask<IReadOnlyList<RunLogEntry>> QueryEntriesAsync(
        string? stageFilter = null,
        LogSeverity? minimumSeverity = null,
        CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var query = _memoryBuffer.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(stageFilter))
            {
                query = query.Where(e => string.Equals(e.Stage, stageFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (minimumSeverity.HasValue)
            {
                query = query.Where(e => e.Severity >= minimumSeverity.Value);
            }

            return query.OrderBy(e => e.SequenceNumber).ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Renders filtered log entries to plain text suitable for clipboard copy (FR-PRG-04).
    /// </summary>
    public async ValueTask<string> RenderPlainTextAsync(
        string? stageFilter = null,
        LogSeverity? minimumSeverity = null,
        CancellationToken cancellationToken = default)
    {
        var entries = await QueryEntriesAsync(stageFilter, minimumSeverity, cancellationToken).ConfigureAwait(false);
        using var stringWriter = new StringWriter();

        foreach (var e in entries)
        {
            await stringWriter.WriteLineAsync($"[{e.Timestamp:yyyy-MM-dd HH:mm:ss.fff}] [{e.Severity}] [{e.Stage}] {e.Message}").ConfigureAwait(false);
        }

        return stringWriter.ToString();
    }

    /// <summary>
    /// Reopens and reads an existing log file from disk.
    /// </summary>
    public static async ValueTask<IReadOnlyList<RunLogEntry>> ReadLogFileAsync(
        string logFilePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logFilePath);

        var results = new List<RunLogEntry>();
        using var stream = new FileStream(logFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);

        string? line;
        while ((line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false)) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var entry = JsonSerializer.Deserialize<RunLogEntry>(line, JsonOptions);
            if (entry != null)
            {
                results.Add(entry);
            }
        }

        return results;
    }

    public async ValueTask DisposeAsync()
    {
        await _writer.DisposeAsync().ConfigureAwait(false);
        await _fileStream.DisposeAsync().ConfigureAwait(false);
        _lock.Dispose();
    }
}
