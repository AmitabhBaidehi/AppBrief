using System.IO;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Pipeline;
using AppBrief.Documents.Catalog;

namespace AppBrief.Documents.Stages;

/// <summary>
/// Inputs the document stage uses to decide what can be written.
/// </summary>
/// <param name="HasSourceCode">True when a readable source root was supplied.</param>
/// <param name="HasDatabase">True when a database connection succeeded.</param>
/// <param name="ProjectName">Project identity for the documents.</param>
/// <param name="DatabaseName">Database identity for database documents.</param>
public sealed record DocumentStageInputs(bool HasSourceCode, bool HasDatabase, string ProjectName, string? DatabaseName);

/// <summary>
/// One registered document this build can write.
/// </summary>
public interface IDocumentProducer
{
    /// <summary>Gets the catalog number.</summary>
    int DocumentNumber { get; }

    /// <summary>Gets the document title.</summary>
    string Title { get; }

    /// <summary>Gets the input the document needs.</summary>
    DocumentInputRequirement Requirement { get; }

    /// <summary>
    /// Writes the document into a folder.
    /// </summary>
    /// <param name="outputDirectory">Folder for this run's outputs.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The files written, in format order.</returns>
    ValueTask<IReadOnlyList<string>> ProduceAsync(string outputDirectory, CancellationToken cancellationToken);
}

/// <summary>
/// A document that was not written because an input is missing.
/// </summary>
/// <param name="DocumentNumber">Catalog number.</param>
/// <param name="Title">Document title.</param>
/// <param name="Reason">Why it was skipped.</param>
public sealed record DocumentSkip(int DocumentNumber, string Title, string Reason);

/// <summary>
/// A document whose generator failed. The run continues; document 15 lists this later.
/// </summary>
/// <param name="DocumentNumber">Catalog number.</param>
/// <param name="Title">Document title.</param>
/// <param name="Cause">What went wrong.</param>
/// <param name="Fix">What to do about it.</param>
public sealed record DocumentFailure(int DocumentNumber, string Title, string Cause, string Fix);

/// <summary>
/// What the document stage did in one run.
/// </summary>
/// <param name="Produced">Documents written.</param>
/// <param name="Skipped">Documents skipped for a missing input.</param>
/// <param name="Failed">Documents whose generator failed.</param>
/// <param name="Status">Overall stage status.</param>
public sealed record DocumentStageOutcome(
    IReadOnlyList<DocumentArtifact> Produced,
    IReadOnlyList<DocumentSkip> Skipped,
    IReadOnlyList<DocumentFailure> Failed,
    WorkStatus Status);

/// <summary>
/// Writes every document whose inputs are valid, publishing each one as soon as it is ready (FR-PRG-05,
/// FR-GEN-07). Documents run in dependency order and independently, so one slow document never holds the others;
/// a failure is recorded and never stops the rest; a document with a missing input is skipped with its reason
/// instead of being written empty.
/// </summary>
public sealed class DocumentWritingStage : IPipelineStage
{
    /// <summary>Stage name used by the run plan.</summary>
    public const string StageName = "documents.write";

    /// <summary>Folder under outputs that holds the documents (revision 1.0 of the pack).</summary>
    public const string RevisionFolder = "1.0";

    private readonly IReadOnlyList<IDocumentProducer> _producers;
    private readonly DocumentStageInputs _inputs;
    private readonly string _outputDirectory;
    private readonly IDocumentArtifactSink? _sink;
    private readonly TimeProvider _timeProvider;
    private readonly int _maxConcurrentAiProducers;

    /// <summary>
    /// Initializes the stage.
    /// </summary>
    /// <param name="producers">Registered documents, in catalog order.</param>
    /// <param name="inputs">What the current run can support.</param>
    /// <param name="outputDirectory">Folder the documents are written into.</param>
    /// <param name="sink">Optional live artifact receiver.</param>
    /// <param name="timeProvider">Time provider for artifact timestamps.</param>
    /// <param name="maxConcurrentAiProducers">Maximum AI document producers allowed to run concurrently.</param>
    public DocumentWritingStage(
        IEnumerable<IDocumentProducer> producers,
        DocumentStageInputs inputs,
        string outputDirectory,
        IDocumentArtifactSink? sink = null,
        TimeProvider? timeProvider = null,
        int maxConcurrentAiProducers = 1)
    {
        ArgumentNullException.ThrowIfNull(producers);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);

        _producers = producers.OrderBy(producer => producer.DocumentNumber).ToList();
        _inputs = inputs;
        _outputDirectory = outputDirectory;
        _sink = sink;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _maxConcurrentAiProducers = Math.Max(1, maxConcurrentAiProducers);
    }

    /// <inheritdoc />
    public string Name => StageName;

    /// <inheritdoc />
    public PipelineLayer Layer => PipelineLayer.L3Writing;

    /// <summary>Gets what the stage did in the last run.</summary>
    public DocumentStageOutcome? LastOutcome { get; private set; }

    /// <inheritdoc />
    public async ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(progress);

        var produced = new List<DocumentArtifact>();
        var skipped = new List<DocumentSkip>();
        var failed = new List<DocumentFailure>();
        var producedGate = new object();

        var writeable = new List<IDocumentProducer>();

        foreach (var producer in _producers)
        {
            if (!Supports(producer.Requirement))
            {
                skipped.Add(new DocumentSkip(
                    producer.DocumentNumber,
                    producer.Title,
                    producer.Requirement == DocumentInputRequirement.Database
                        ? "Needs a database: connect to the database and choose it on the Inputs screen."
                        : "Needs source code: choose a readable source folder on the Inputs screen."));
                continue;
            }

            writeable.Add(producer);
        }

        Directory.CreateDirectory(_outputDirectory);

        using var aiGate = new SemaphoreSlim(_maxConcurrentAiProducers, _maxConcurrentAiProducers);
        var documents = new DocumentProgressAggregator(progress, writeable.Count);
        var tasks = writeable.Select((producer, index) => Task.Run(async () =>
        {
            var reporter = documents.ForProducer(index);
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            var isAiProducer = producer.DocumentNumber is 1 or 16
                || producer.GetType().Name.Contains("Ai", StringComparison.Ordinal);
            var acquiredGate = false;
            try
            {
                if (isAiProducer)
                {
                    await aiGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                    acquiredGate = true;
                }

                var paths = producer is IProgressDocumentProducer progressProducer
                    ? await progressProducer.ProduceAsync(_outputDirectory, reporter, cancellationToken).ConfigureAwait(false)
                    : await producer.ProduceAsync(_outputDirectory, cancellationToken).ConfigureAwait(false);
                var artifact = new DocumentArtifact(producer.DocumentNumber, producer.Title, paths, _timeProvider.GetUtcNow());

                lock (producedGate)
                {
                    produced.Add(artifact);
                }

                _sink?.Publish(artifact);
                documents.MarkDone(index);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // The run is stopping: the documents already written stay on disk.
            }
            catch (Exception ex) when (IsRecoverable(ex))
            {
                documents.MarkDone(index, $"Could not write {producer.Title}: {ex.Message}");
                lock (producedGate)
                {
                    failed.Add(new DocumentFailure(
                        producer.DocumentNumber,
                        producer.Title,
                        $"The document could not be written: {ex.Message}",
                        "Open the log, then run the analysis again."));
                }
            }
            finally
            {
                if (acquiredGate)
                {
                    aiGate.Release();
                }
            }
        }, cancellationToken)).ToList();

        try
        {
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Cancellation is reported through the status below.
        }

        var orderedProduced = produced.OrderBy(item => item.DocumentNumber).ToList();

        try
        {
            if (orderedProduced.Count > 0)
            {
                await WriteIndexAsync(orderedProduced, skipped, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (IsRecoverable(ex))
        {
            failed.Add(new DocumentFailure(
                0,
                "Document index",
                $"The list of written documents could not be saved: {ex.Message}",
                "Open the log, then run the analysis again."));
        }

        var status = cancellationToken.IsCancellationRequested
            ? WorkStatus.Cancelled
            : failed.Count > 0
                ? WorkStatus.Warning
                : WorkStatus.Done;

        LastOutcome = new DocumentStageOutcome(orderedProduced, skipped, failed, status);
        progress.ReportProgress(new RunProgressSnapshot(
            Name,
            1,
            1,
            $"{orderedProduced.Count} documents written, {skipped.Count} skipped"));
        return status;
    }

    private async Task WriteIndexAsync(
        IReadOnlyList<DocumentArtifact> documents,
        IReadOnlyList<DocumentSkip> skipped,
        CancellationToken cancellationToken)
    {
        var entriesByNumber = new Dictionary<int, DocumentOutputIndexEntry>();
        foreach (var mapping in RecoveryDeliverableMapping.Documents.Where(item => item.LegacyGeneratorId is not null))
        {
            var titleKey = NormalizeOutputName(mapping.LegacyName);
            var files = Directory.EnumerateFiles(_outputDirectory, "*", SearchOption.TopDirectoryOnly)
                .Where(path => Path.GetExtension(path).ToUpperInvariant() is ".DOCX" or ".MD" or ".PDF")
                .Where(path => NormalizeOutputName(Path.GetFileNameWithoutExtension(path)).Contains(titleKey, StringComparison.Ordinal))
                .OrderBy(path => Path.GetExtension(path) is ".docx" ? 0 : Path.GetExtension(path) is ".md" ? 1 : 2)
                .ToList();
            if (files.Count > 0)
            {
                entriesByNumber[mapping.LegacyGeneratorId!.Value] = new DocumentOutputIndexEntry(
                    mapping.LegacyGeneratorId.Value,
                    mapping.LegacyName,
                    files.Select(path => Path.GetRelativePath(_outputDirectory, path)).ToList(),
                    files.Select(File.GetLastWriteTimeUtc).Max(),
                    "Generated");
            }
        }

        foreach (var document in documents)
        {
            entriesByNumber[document.DocumentNumber] = new DocumentOutputIndexEntry(
                document.DocumentNumber,
                document.Title,
                document.Paths.Select(path => Path.GetRelativePath(_outputDirectory, Path.GetFullPath(path))).ToList(),
                document.ReadyAtUtc,
                "Generated");
        }

        foreach (var item in skipped)
        {
            if (!entriesByNumber.ContainsKey(item.DocumentNumber))
            {
                entriesByNumber[item.DocumentNumber] = new DocumentOutputIndexEntry(
                    item.DocumentNumber, item.Title, Array.Empty<string>(), _timeProvider.GetUtcNow(), "Skipped", item.Reason);
            }
        }

        var entries = entriesByNumber.Values.OrderBy(item => item.DocumentNumber).ToList();

        var path = Path.Combine(_outputDirectory, DocumentOutputIndex.FileName);
        await using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        await System.Text.Json.JsonSerializer.SerializeAsync(stream, entries, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    private static string NormalizeOutputName(string value) => new(value
        .Where(char.IsLetterOrDigit)
        .Select(char.ToUpperInvariant)
        .ToArray());

    private static bool IsRecoverable(Exception ex) =>
        ex is not OutOfMemoryException and not StackOverflowException and not AccessViolationException;

    private bool Supports(DocumentInputRequirement requirement) => requirement switch
    {
        DocumentInputRequirement.SourceCode => _inputs.HasSourceCode,
        DocumentInputRequirement.Database => _inputs.HasDatabase,
        _ => true
    };
}
