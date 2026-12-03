using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Mascot;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Security;
using AppBrief.Documents.Stages;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>
/// Live run screen: overall progress, stage list, counters, log and the run outcome (FR-PRG-01 to FR-PRG-06).
/// </summary>
public sealed partial class RunQueueRow : ObservableObject
{
    public RunQueueRow(int number, string title)
    {
        Number = number;
        Title = title;
    }

    public int Number { get; }

    public string Title { get; }

    [ObservableProperty]
    private string _status = "Queued";

    public bool IsQueued => Status == "Queued";

    public bool IsGenerating => Status == "Generating";

    public bool IsCompleted => Status == "Completed";

    public bool IsSkipped => Status is "Skipped" or "Error";

    public string StatusLabel => Status;

    partial void OnStatusChanged(string value)
    {
        OnPropertyChanged(nameof(IsQueued));
        OnPropertyChanged(nameof(IsGenerating));
        OnPropertyChanged(nameof(IsCompleted));
        OnPropertyChanged(nameof(IsSkipped));
        OnPropertyChanged(nameof(StatusLabel));
    }
}

/// <summary>
/// One of the four micro-pipeline phases shown above the workspace.
/// </summary>
public sealed partial class MicroStageRow : ObservableObject
{
    public MicroStageRow(int number, string label)
    {
        Number = number;
        Label = label;
    }

    public int Number { get; }

    public string Label { get; }

    [ObservableProperty]
    private string _state = "Queued";

    public bool IsActive => State == "Running";

    public bool IsComplete => State == "Done";

    partial void OnStateChanged(string value)
    {
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(IsComplete));
    }
}

public sealed partial class LiveRunViewModel : ObservableObject, IRunProgressReporter, IDocumentArtifactSink, IDisposable
{
    /// <summary>Maximum number of log lines kept in memory.</summary>
    public const int MaxLogLines = 5000;

    /// <summary>How often queued engine events are applied to the UI.</summary>
    public const int FlushIntervalMilliseconds = 250;

    private readonly IRunHost _host;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _timeProvider;
    private readonly IConfirmationService _confirmation;
    private readonly IMascotService _mascot;
    private readonly bool _ownsMascot;
    private readonly IUserNotificationService? _notificationService;
    private readonly ConcurrentQueue<RunProgressSnapshot> _pending = new();
    private readonly object _drainGate = new();
    private readonly Dictionary<string, LiveStageRow> _rowsByStage = new(StringComparer.Ordinal);
    private readonly Dictionary<string, LiveStageRow> _rowsByStep = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (int Completed, int Total)> _stageProgress = new(StringComparer.Ordinal);

    private ITimer? _flushTimer;
    private PipelinePauseTokenSource? _pauseToken;
    private CancellationTokenSource? _cancellation;
    private RunPlan? _plan;
    private DateTimeOffset _startedAt;
    private long _logSequence;
    private long _eventsReceived;
    private long _uiUpdates;
    private bool _disposed;

    [ObservableProperty]
    private RunHeaderState _headerState = RunHeaderState.Preparing;

    [ObservableProperty]
    private AppRunState _runState = AppRunState.Idle;

    [ObservableProperty]
    private double _overallProgress;

    [ObservableProperty]
    private string _progressText = "0%";

    [ObservableProperty]
    private string _etaText = "Estimating…";

    [ObservableProperty]
    private string _elapsedText = "00:00";

    [ObservableProperty]
    private int _files;

    [ObservableProperty]
    private int _entities;

    [ObservableProperty]
    private int _warnings;

    [ObservableProperty]
    private string _completionMessage = "Nothing has run yet.";

    [ObservableProperty]
    private string _currentItem = "Idle";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _logsPath = string.Empty;

    [ObservableProperty]
    private string? _selectedStageFilter = "All stages";

    [ObservableProperty]
    private string? _selectedSeverityFilter = "All";

    [ObservableProperty]
    private bool _hasArtifacts;

    [ObservableProperty]
    private bool _isLogExpanded = true;

    [ObservableProperty]
    private bool _isAutoScrollEnabled = true;

    /// <summary>Gets the document generation queue for the started run.</summary>
    public ObservableCollection<RunQueueRow> Queue { get; } = new();

    /// <summary>Gets the four micro-pipeline phases.</summary>
    public ObservableCollection<MicroStageRow> MicroStages { get; } = new()
    {
        new MicroStageRow(1, "Scanning Code"),
        new MicroStageRow(2, "Inspecting Database"),
        new MicroStageRow(3, "Architecture & Diagrams"),
        new MicroStageRow(4, "Generating Documents")
    };

    /// <summary>Gets the number of documents generated in this run.</summary>
    public int CompletedDocumentCount => Queue.Count(row => row.IsCompleted);

    /// <summary>Gets the completion summary line.</summary>
    public string CompletionSummary => $"Completed in {ElapsedText} · {CompletedDocumentsText}";

    /// <summary>Gets the generated document count with correct plural wording.</summary>
    public string CompletedDocumentsText => $"{CompletedDocumentCount} document{(CompletedDocumentCount == 1 ? string.Empty : "s")} generated";

    /// <summary>Gets a value indicating whether the "All" severity filter is active.</summary>
    public bool IsAllSeverity
    {
        get => SelectedSeverityFilter == "All";
        set { if (value) { SelectedSeverityFilter = "All"; } }
    }

    /// <summary>Gets a value indicating whether the "Info" severity filter is active.</summary>
    public bool IsInfoSeverity
    {
        get => SelectedSeverityFilter == "Info";
        set { if (value) { SelectedSeverityFilter = "Info"; } }
    }

    /// <summary>Gets a value indicating whether the "Warnings" severity filter is active.</summary>
    public bool IsWarningSeverity
    {
        get => SelectedSeverityFilter == "Warning";
        set { if (value) { SelectedSeverityFilter = "Warning"; } }
    }

    /// <summary>
    /// Initializes the Live run view model.
    /// </summary>
    /// <param name="host">Run host (real engine, or a fake in tests).</param>
    /// <param name="dispatcher">UI dispatcher for collection updates.</param>
    /// <param name="confirmation">Confirmation service for Cancel.</param>
    /// <param name="timeProvider">Optional time provider.</param>
    public LiveRunViewModel(
        IRunHost host,
        IUiDispatcher dispatcher,
        IConfirmationService confirmation,
        TimeProvider? timeProvider = null,
        IMascotService? mascot = null,
        IUserNotificationService? notificationService = null)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _confirmation = confirmation ?? throw new ArgumentNullException(nameof(confirmation));
        _timeProvider = timeProvider ?? TimeProvider.System;
        _ownsMascot = mascot is null;
        _mascot = mascot ?? new MascotService();
        _notificationService = notificationService;
    }

    /// <summary>Raised when the user leaves the screen for Inputs.</summary>
    public event EventHandler? BackToInputsRequested;

    /// <summary>Raised when the user opens the Documents screen after a run.</summary>
    public event EventHandler? DocumentsRequested;

    /// <summary>Opens the Documents screen.</summary>
    [RelayCommand]
    public void OpenDocuments() => DocumentsRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Gets the stage rows.</summary>
    public ObservableCollection<LiveStageRow> Stages { get; } = new();

    /// <summary>Gets the bounded live log.</summary>
    public ObservableCollection<LiveLogEntry> Log { get; } = new();

    /// <summary>Gets the filtered log.</summary>
    public ObservableCollection<LiveLogEntry> VisibleLog { get; } = new();

    /// <summary>Gets the produced artifacts.</summary>
    public ObservableCollection<ArtifactRow> Artifacts { get; } = new();

    /// <summary>Gets the documents written so far in this run, in catalog order (FR-PRG-05).</summary>
    public ObservableCollection<DocumentArtifact> ReadyDocuments { get; } = new();

    /// <inheritdoc />
    public void Publish(DocumentArtifact artifact)
    {
        ArgumentNullException.ThrowIfNull(artifact);

        _dispatcher.Invoke(() =>
        {
            lock (ReadyDocuments)
            {
                var index = ReadyDocuments.ToList().FindIndex(item => item.DocumentNumber == artifact.DocumentNumber);
                if (index >= 0)
                {
                    ReadyDocuments[index] = artifact;
                }
                else
                {
                    ReadyDocuments.Add(artifact);
                }

                HasArtifacts = true;
                OnPropertyChanged(nameof(ReadyDocuments));

                var queueRow = Queue.FirstOrDefault(row => row.Number == artifact.DocumentNumber);
                if (queueRow is not null)
                {
                    queueRow.Status = "Completed";
                }

                if (Queue.All(row => !row.IsGenerating))
                {
                    var next = Queue.FirstOrDefault(row => row.IsQueued);
                    if (next is not null)
                    {
                        next.Status = "Generating";
                    }
                }

                AddLog("Documents", LiveLogSeverity.Info, $"Completed {artifact.Title}.");

                OnPropertyChanged(nameof(CompletedDocumentCount));
                OnPropertyChanged(nameof(CompletedDocumentsText));
                OnPropertyChanged(nameof(CompletionSummary));
            }
        });
    }

    /// <summary>Gets the stage filter options.</summary>
    public ObservableCollection<string> StageFilters { get; } = new() { "All stages" };

    /// <summary>Gets the severity filter options.</summary>
    public ObservableCollection<string> SeverityFilters { get; } = new() { "All", "Info", "Warning", "Error" };

    /// <summary>Gets the number of engine events received.</summary>
    public long EventsReceived => Interlocked.Read(ref _eventsReceived);

    [ObservableProperty]
    private string _activeAiModelText = "Deterministic";

    [ObservableProperty]
    private string _diagramStatusText = string.Empty;

    [ObservableProperty]
    private bool _isDrawingDiagrams;

    /// <summary>Gets a value indicating whether the diagram step should be shown in the header.</summary>
    public bool HasDiagramStatus => IsDrawingDiagrams && !string.IsNullOrWhiteSpace(DiagramStatusText);

    partial void OnDiagramStatusTextChanged(string value) => OnPropertyChanged(nameof(HasDiagramStatus));

    partial void OnIsDrawingDiagramsChanged(bool value) => OnPropertyChanged(nameof(HasDiagramStatus));

    /// <summary>Gets the number of UI batches applied.</summary>
    public long UiUpdates => Interlocked.Read(ref _uiUpdates);

    /// <summary>Gets the header label shown to the user.</summary>
    public string HeaderLabel => HeaderState switch
    {
        RunHeaderState.Preparing => "Preparing",
        RunHeaderState.Running => "Running",
        RunHeaderState.Paused => "Paused",
        RunHeaderState.Cancelling => "Cancelling",
        RunHeaderState.CancelledResumable => "Cancelled",
        RunHeaderState.Completed => "Completed",
        RunHeaderState.CompletedWithWarnings => "Completed with warnings",
        _ => "Failed"
    };

    /// <summary>Gets the file count shown in the counters, or a dash when the stages do not report files.</summary>
    public string FilesText => Files == 0 ? "—" : Files.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>Gets the icon symbol name for the header state.</summary>
    public string HeaderGlyph => HeaderState switch
    {
        RunHeaderState.Preparing => "Clock24",
        RunHeaderState.Running => "ArrowSync24",
        RunHeaderState.Paused => "Pause24",
        RunHeaderState.Cancelling => "Dismiss24",
        RunHeaderState.CancelledResumable => "Stop24",
        RunHeaderState.Completed => "Checkmark24",
        RunHeaderState.CompletedWithWarnings => "Warning24",
        _ => "ErrorCircle24"
    };

    public bool HeaderIsFailed => HeaderState == RunHeaderState.Failed;

    /// <summary>Gets a value indicating whether the run can be paused.</summary>
    public bool CanPause => IsBusy && HeaderState == RunHeaderState.Running;

    /// <summary>Gets a value indicating whether the run can be resumed.</summary>
    public bool CanResumeRun => HeaderState == RunHeaderState.Paused || HeaderState == RunHeaderState.CancelledResumable;

    /// <summary>Gets a value indicating whether the run can be cancelled.</summary>
    public bool CanCancel => IsBusy;

    /// <summary>Gets a value indicating whether the run has finished.</summary>
    public bool IsFinished => !IsBusy && HeaderState is RunHeaderState.Completed or RunHeaderState.CompletedWithWarnings or RunHeaderState.Failed or RunHeaderState.CancelledResumable;

    /// <summary>
    /// Starts a run.
    /// </summary>
    /// <param name="request">Run request built from the Inputs screen.</param>
    /// <returns>A task that completes when the run ends.</returns>
    public async Task StartAsync(RunRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (IsBusy)
        {
            return;
        }

        Reset();
        IsBusy = true;
        HeaderState = RunHeaderState.Preparing;
        RunState = AppRunState.Scanning;
        _mascot.SetState(MascotState.Scanning, "Scanning the selected application inputs.");
        CompletionMessage = "Preparing the analysis.";
        LogsPath = _host.LogsDirectory(request.WorkspaceRoot);
        AddLog("Run", LiveLogSeverity.Info, "Preparing the analysis.");

        _startedAt = _timeProvider.GetUtcNow();
        _pauseToken = new PipelinePauseTokenSource();
        _cancellation = new CancellationTokenSource();
        StartFlushTimer();

        try
        {
            _plan = _host.CreatePlan(request);
            BuildQueue(request);
            BuildStageRows(_plan);
            HeaderState = RunHeaderState.Running;
            AddLog("Run", LiveLogSeverity.Info, $"Started {Stages.Count} stages.");

            var result = await _host.ExecuteAsync(_plan, this, _pauseToken, _cancellation.Token).ConfigureAwait(true);
            FlushPending();
            await ApplyResultAsync(result).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            HeaderState = RunHeaderState.CancelledResumable;
            RunState = AppRunState.Cancelled;
            _mascot.SetState(MascotState.Idle);
            CompletionMessage = "Stopped. Results saved so far are kept.";
            AddLog("Run", LiveLogSeverity.Warning, "The run was cancelled. Results saved so far are kept.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            HeaderState = RunHeaderState.Failed;
            RunState = AppRunState.Failed;
            _mascot.SetState(MascotState.Warning, "The run could not complete. Review the run details.");
            CompletionMessage = $"The analysis stopped: {SecretMasker.Mask(ex.Message)} What it affects: no further results are produced. What to do: check the log and start again.";
            AddLog("Run", LiveLogSeverity.Error, ex.Message);
            _notificationService?.NotifyRunCompleted("Analysis Failed", CompletionMessage, isError: true);
        }
        finally
        {
            IsBusy = false;
            FlushPending();
            StopFlushTimer();
            RaiseCommandStates();
        }
    }

    /// <inheritdoc />
    public void ReportProgress(RunProgressSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        Interlocked.Increment(ref _eventsReceived);
        _pending.Enqueue(snapshot);
    }

    /// <summary>
    /// Applies queued engine events to the UI in one batch (throttling).
    /// </summary>
    public void FlushPending()
    {
        if (!Monitor.TryEnter(_drainGate))
        {
            return;
        }

        try
        {
            var applied = false;
            while (_pending.TryDequeue(out var snapshot))
            {
                applied = true;
                _dispatcher.Invoke(() => ApplySnapshot(snapshot));
            }

            if (applied)
            {
                Interlocked.Increment(ref _uiUpdates);
                _dispatcher.Invoke(UpdateAggregates);
            }
            else if (IsBusy)
            {
                var elapsedText = FormatDuration(_timeProvider.GetUtcNow() - _startedAt);
                if (!string.Equals(elapsedText, ElapsedText, StringComparison.Ordinal))
                {
                    _dispatcher.Invoke(() => ElapsedText = elapsedText);
                }
            }
        }
        finally
        {
            Monitor.Exit(_drainGate);
        }
    }

    /// <summary>
    /// Builds the text copied from the log panel (already secret-masked).
    /// </summary>
    /// <returns>The filtered log as plain text.</returns>
    public string BuildLogText()
    {
        return string.Join(
            Environment.NewLine,
            VisibleLog.Select(entry => $"{entry.TimeLabel} {entry.Stage} {entry.SeverityLabel} {entry.Message}"));
    }

    /// <summary>
    /// Requests a pause.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanPause))]
    public void Pause()
    {
        _pauseToken?.RequestPause();
        HeaderState = RunHeaderState.Paused;
        AddLog("Run", LiveLogSeverity.Info, "Paused. Resume when you are ready.");
        RaiseCommandStates();
    }

    /// <summary>
    /// Resumes a paused run.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanResumeRun))]
    public void ResumeRun()
    {
        HeaderState = RunHeaderState.Running;
        AddLog("Run", LiveLogSeverity.Info, "Resumed.");
        RaiseCommandStates();
    }

    /// <summary>
    /// Cancels the run after confirmation.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanCancel))]
    public void Cancel()
    {
        var confirmed = _confirmation.Confirm(
            "Stop the analysis?",
            "Stops the analysis. Results saved so far are kept and you can resume later.");

        if (!confirmed)
        {
            AddLog("Run", LiveLogSeverity.Info, "Cancel was dismissed. The analysis keeps running.");
            return;
        }

        HeaderState = RunHeaderState.Cancelling;
        AddLog("Run", LiveLogSeverity.Warning, "Cancelling the run.");
        _cancellation?.Cancel();
        RaiseCommandStates();
    }

    /// <summary>
    /// Goes back to the Inputs screen.
    /// </summary>
    [RelayCommand]
    public void BackToInputs()
    {
        BackToInputsRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        StopFlushTimer();
        _cancellation?.Dispose();
        if (_ownsMascot && _mascot is IDisposable disposableMascot)
        {
            disposableMascot.Dispose();
        }
        _pauseToken = null;
        _disposed = true;
    }

    partial void OnSelectedStageFilterChanged(string? value) => RebuildVisibleLog();


    partial void OnHeaderStateChanged(RunHeaderState value)
    {
        OnPropertyChanged(nameof(HeaderIsFailed));
        OnPropertyChanged(nameof(HeaderLabel));
        OnPropertyChanged(nameof(HeaderGlyph));
        OnPropertyChanged(nameof(IsFinished));
        RaiseCommandStates();
    }

    partial void OnSelectedSeverityFilterChanged(string? value)
    {
        OnPropertyChanged(nameof(IsAllSeverity));
        OnPropertyChanged(nameof(IsInfoSeverity));
        OnPropertyChanged(nameof(IsWarningSeverity));
        RebuildVisibleLog();
    }

    partial void OnIsBusyChanged(bool value) => RaiseCommandStates();

    partial void OnFilesChanged(int value) => OnPropertyChanged(nameof(FilesText));

    partial void OnHasArtifactsChanged(bool value) => OnPropertyChanged(nameof(HasArtifacts));

    private async Task ApplyResultAsync(RunExecutionResult result)
    {
        var coverage = await _host.ReadCoverageAsync(CancellationToken.None).ConfigureAwait(true);
        var failed = result.StepResults.Any(step => step.Status == StepStatus.Failed);
        var warned = result.StepResults.Any(step => step.Status is StepStatus.Warning or StepStatus.Skipped or StepStatus.Cancelled);

        var finalEntities = 0;
        foreach (var stepResult in result.StepResults)
        {
            if (_rowsByStep.TryGetValue(stepResult.StepId.Value, out var row))
            {
                row.Status = stepResult.Status;
                row.ElapsedText = FormatDuration(stepResult.Duration);
                var unitFailure = stepResult.UnitResults
                    .FirstOrDefault(unit => unit.Status == WorkStatus.Failed && !string.IsNullOrWhiteSpace(unit.ErrorMessage))
                    ?.ErrorMessage;
                row.Detail = stepResult.SkipReason ?? unitFailure ?? (stepResult.Status is StepStatus.Done ? string.Empty : "The stage did not finish. Open the log for the details.");
                row.CurrentItem = stepResult.Status == StepStatus.Done
                    && !string.Equals(stepResult.StepId.Value, "documents.write", StringComparison.Ordinal)
                        ? "Finished"
                        : row.CurrentItem;

                if (stepResult.Status == StepStatus.Failed)
                {
                    AddLog(row.Name, LiveLogSeverity.Error, stepResult.SkipReason ?? unitFailure ?? "The stage failed.");
                }
                else if (stepResult.Status is StepStatus.Warning or StepStatus.Skipped)
                {
                    AddLog(row.Name, LiveLogSeverity.Warning, stepResult.SkipReason ?? "The stage finished with warnings.");
                }
            }

            var units = stepResult.UnitResults;
            finalEntities += units.Count;
            Warnings += units.Count(unit => unit.Status is WorkStatus.Warning or WorkStatus.Failed);
            Files += units.Count(unit => unit.UnitKey.Contains('/', StringComparison.OrdinalIgnoreCase) || unit.UnitKey.Contains(System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        }

        Entities = finalEntities;

        var incomplete = !coverage.IsComplete && coverage.TotalItems > 0;
        if (incomplete)
        {
            Warnings += coverage.SkippedCount + coverage.UnsupportedCount + coverage.UnresolvedCount + coverage.FailedCount;
        }

        if (failed)
        {
            HeaderState = RunHeaderState.Failed;
            RunState = AppRunState.Failed;
            _mascot.SetState(MascotState.Warning, "A stage failed. Review the run details.");
            CompletionMessage = "Finished with a failed stage. What it affects: later results for that stage are missing. What to do: open the log, fix the cause and run again.";
        }
        else if (warned || incomplete || Warnings > 0)
        {
            HeaderState = RunHeaderState.CompletedWithWarnings;
            RunState = AppRunState.Warning;
            _mascot.SetState(MascotState.Warning, "The run finished with items that need review.");
            CompletionMessage = incomplete
                ? $"Finished with items that need review: {coverage.TotalItems} items, {coverage.AnalyzedCount} covered, {coverage.TotalItems - coverage.AnalyzedCount} need review."
                : "Finished with warnings. Open the log to see what was skipped.";
        }
        else
        {
            HeaderState = RunHeaderState.Completed;
            RunState = AppRunState.Success;
            _mascot.SetState(MascotState.Success, "Documentation is ready.");
            CompletionMessage = "Finished. Every stage completed.";
        }

        FinishQueue();
        IsDrawingDiagrams = false;
        DiagramStatusText = string.Empty;
        UpdateMicroStages();
        OverallProgress = 100;
        ProgressText = "100%";
        EtaText = "Done";
        ElapsedText = FormatDuration(_timeProvider.GetUtcNow() - _startedAt);
        CurrentItem = "Finished";
        AddLog("Run", LiveLogSeverity.Info, CompletionMessage);
        _notificationService?.NotifyRunCompleted(
            failed ? "Analysis Failed" : "Analysis Complete",
            CompletionMessage,
            isError: failed);
        RaiseCommandStates();
    }

    private void ApplySnapshot(RunProgressSnapshot snapshot)
    {
        if (string.Equals(snapshot.StageName, "ai.router", StringComparison.Ordinal))
        {
            var msg = snapshot.CurrentItem ?? string.Empty;
            if (msg.StartsWith("ACTIVE:", StringComparison.Ordinal))
            {
                var parts = msg["ACTIVE:".Length..].Split('|', 2);
                if (parts.Length == 2)
                {
                    ActiveAiModelText = $"AI: {parts[0]} · {parts[1]}";
                    AddLog("AI", LiveLogSeverity.Info, $"Waiting for {parts[0]} ({parts[1]})…");
                }
            }
            else if (msg.StartsWith("FAILOVER:", StringComparison.Ordinal))
            {
                var parts = msg["FAILOVER:".Length..].Split('|', 3);
                if (parts.Length == 3)
                {
                    AddLog("AI Router", LiveLogSeverity.Warning, $"{parts[0]}/{parts[1]} failed ({parts[2]}); switching to next available model/provider.");
                }
            }
            else if (msg.StartsWith("SUCCESS:", StringComparison.Ordinal))
            {
                var parts = msg["SUCCESS:".Length..].Split('|', 2);
                if (parts.Length == 2)
                {
                    ActiveAiModelText = $"AI: {parts[0]} · {parts[1]} answered";
                }
            }
            return;
        }

        if (!_rowsByStage.TryGetValue(snapshot.StageName, out var row))
        {
            return;
        }

        if (row.Status == StepStatus.Queued)
        {
            row.Status = StepStatus.Running;
            AddLog(row.Name, LiveLogSeverity.Info, "Started.");
        }

        var reportedTotal = Math.Max(snapshot.TotalUnits, snapshot.CompletedUnits);
        var reportedCompleted = Math.Min(snapshot.CompletedUnits, reportedTotal);
        if (string.Equals(snapshot.StageName, DocumentWritingStage.StageName, StringComparison.Ordinal))
        {
            var percentText = reportedTotal > 0
                ? Math.Clamp(reportedCompleted * 100 / reportedTotal, 0, 100).ToString(CultureInfo.InvariantCulture) + "%"
                : null;
            var message = reportedTotal > 0
                ? percentText is null
                    ? $"Preparing documentation: {reportedCompleted} of {reportedTotal} reported units complete."
                    : $"Preparing documentation: {percentText} — {reportedCompleted} of {reportedTotal} reported units complete."
                : "Preparing documentation from the completed analysis.";
            var current = string.IsNullOrWhiteSpace(snapshot.CurrentItem)
                ? message
                : percentText is null
                    ? $"Generating: {snapshot.CurrentItem} ({reportedCompleted} of {reportedTotal} reported units complete)."
                    : $"Generating: {snapshot.CurrentItem} ({reportedCompleted} of {reportedTotal} reported units complete — {percentText}).";
            _mascot.SetState(MascotState.Generating, current);
        }
        else
        {
            var message = reportedTotal > 0
                ? $"Analyzing selected inputs: {reportedCompleted} of {reportedTotal} reported units complete."
                : "Analyzing the selected application inputs.";
            _mascot.SetState(MascotState.Scanning, message);
        }

        var itemChanged = !string.IsNullOrWhiteSpace(snapshot.CurrentItem)
            && !string.Equals(row.CurrentItem, snapshot.CurrentItem, StringComparison.Ordinal);
        row.CurrentItem = string.IsNullOrWhiteSpace(snapshot.CurrentItem) ? row.CurrentItem : snapshot.CurrentItem;
        if (reportedTotal > 0)
        {
            _stageProgress[snapshot.StageName] = (reportedCompleted, reportedTotal);
        }
        CurrentItem = row.CurrentItem;
        if (!string.IsNullOrWhiteSpace(row.CurrentItem))
        {
            CompletionMessage = row.CurrentItem;
        }

        // Diagrams are drawn inside the document producers as well as in their own stage: name that work
        // instead of leaving the header on the document title.
        var diagramStep = string.Equals(snapshot.StageName, DiagramWritingStage.StageName, StringComparison.Ordinal)
            || (row.CurrentItem?.Contains("diagram", StringComparison.OrdinalIgnoreCase) ?? false);
        if (diagramStep)
        {
            IsDrawingDiagrams = true;
            DiagramStatusText = string.IsNullOrWhiteSpace(row.CurrentItem) ? "Drawing diagrams" : row.CurrentItem;
            _mascot.SetState(MascotState.Generating, DiagramStatusText);
            if (itemChanged)
            {
                AddLog("Diagrams", LiveLogSeverity.Info, DiagramStatusText);
            }
        }
        else
        {
            IsDrawingDiagrams = false;
            DiagramStatusText = string.Empty;
        }

        if (itemChanged && string.Equals(snapshot.StageName, DocumentWritingStage.StageName, StringComparison.Ordinal))
        {
            MarkActiveAiQueueRow(snapshot.CurrentItem!);
            AddLog(row.Name, LiveLogSeverity.Info, snapshot.CurrentItem!);
        }
    }

    private void UpdateAggregates()
    {
        UpdateMicroStages();

        var completed = _stageProgress.Values.Sum(value => value.Completed);
        var total = _stageProgress.Values.Sum(value => Math.Max(value.Total, value.Completed));

        Entities = completed;

        if (total > 0)
        {
            OverallProgress = Math.Clamp(completed * 100d / total, 0, 100);
            ProgressText = OverallProgress.ToString("N0", CultureInfo.InvariantCulture) + "%";
        }

        var elapsed = _timeProvider.GetUtcNow() - _startedAt;
        ElapsedText = FormatDuration(elapsed);

        if (completed <= 0 || elapsed.TotalSeconds < 1 || total <= completed)
        {
            EtaText = total > 0 && total <= completed ? "Almost done" : "Estimating…";
            return;
        }

        var unitsPerSecond = completed / elapsed.TotalSeconds;
        var remaining = (total - completed) / unitsPerSecond;
        EtaText = "About " + FormatDuration(TimeSpan.FromSeconds(remaining));
    }

    private void BuildStageRows(RunPlan plan)
    {
        Stages.Clear();
        _rowsByStage.Clear();
        _rowsByStep.Clear();
        _stageProgress.Clear();
        StageFilters.Clear();
        StageFilters.Add("All stages");

        foreach (var step in plan.Steps)
        {
            var row = new LiveStageRow(step.Id, step.StageId.Value, step.Layer);
            Stages.Add(row);
            _rowsByStage[step.StageId.Value] = row;
            _rowsByStep[step.Id.Value] = row;
            StageFilters.Add(step.StageId.Value);
        }
    }

    private void BuildQueue(RunRequest request)
    {
        Queue.Clear();
        foreach (var id in request.SelectedDocumentIds ?? Enumerable.Empty<int>())
        {
            var entry = DeliverableCatalog.Documents.FirstOrDefault(document => document.Id == id);
            Queue.Add(new RunQueueRow(id, entry?.Title ?? $"Document {id}"));
        }

        if (Queue.Count > 0)
        {
            Queue[0].Status = "Generating";
        }

        OnPropertyChanged(nameof(CompletedDocumentCount));
        OnPropertyChanged(nameof(CompletedDocumentsText));
        OnPropertyChanged(nameof(CompletionSummary));
    }

    private void UpdateMicroStages()
    {
        foreach (var phase in MicroStages)
        {
            if (phase.Number == 3 && IsDrawingDiagrams)
            {
                phase.State = "Running";
                continue;
            }

            var matches = Stages.Where(row => phase.Number switch
            {
                1 => row.Name.Contains("code", StringComparison.OrdinalIgnoreCase) || row.Name.Contains("scan", StringComparison.OrdinalIgnoreCase) || row.Name.Contains("inventory", StringComparison.OrdinalIgnoreCase),
                2 => row.Name.Contains("database", StringComparison.OrdinalIgnoreCase) || row.Name.Contains("schema", StringComparison.OrdinalIgnoreCase),
                3 => row.Name.Contains("diagram", StringComparison.OrdinalIgnoreCase) || row.Name.Contains("graph", StringComparison.OrdinalIgnoreCase),
                _ => row.Name.Contains("document", StringComparison.OrdinalIgnoreCase) || row.Name.Contains("write", StringComparison.OrdinalIgnoreCase)
            }).ToList();

            phase.State = matches.Count == 0
                ? "Queued"
                : matches.All(row => row.Status == StepStatus.Done)
                    ? "Done"
                    : matches.Any(row => row.Status == StepStatus.Running)
                        ? "Running"
                        : "Queued";
        }
    }

    private void MarkActiveAiQueueRow(string currentItem)
    {
        var activeNumber = currentItem.StartsWith("Reverse-engineered SRS", StringComparison.OrdinalIgnoreCase) ? 10
            : currentItem.StartsWith("High-Level Design", StringComparison.OrdinalIgnoreCase) ? 11
            : currentItem.StartsWith("Low-Level Design", StringComparison.OrdinalIgnoreCase) ? 12
            : currentItem.StartsWith("Project Overview", StringComparison.OrdinalIgnoreCase) ? 16
            : 0;

        if (activeNumber == 0)
        {
            return;
        }

        foreach (var row in Queue.Where(r => r.Number == activeNumber && r.IsQueued))
        {
            row.Status = "Generating";
        }
    }

    private void FinishQueue()
    {
        foreach (var row in Queue.Where(row => row.IsQueued || row.IsGenerating))
        {
            var produced = ReadyDocuments.Any(document => document.DocumentNumber == row.Number);
            row.Status = produced ? "Completed" : "Skipped";
        }

        OnPropertyChanged(nameof(CompletedDocumentCount));
        OnPropertyChanged(nameof(CompletedDocumentsText));
        OnPropertyChanged(nameof(CompletionSummary));
    }

    private void Reset()
    {
        Stages.Clear();
        Queue.Clear();
        foreach (var phase in MicroStages)
        {
            phase.State = "Queued";
        }
        IsDrawingDiagrams = false;
        DiagramStatusText = string.Empty;
        _rowsByStage.Clear();
        _rowsByStep.Clear();
        _stageProgress.Clear();
        lock (_drainGate)
        {
            while (_pending.TryDequeue(out _))
            {
                // Drain stale events from a previous run.
            }
        }

        Log.Clear();
        VisibleLog.Clear();
        Artifacts.Clear();
        ReadyDocuments.Clear();
        HasArtifacts = false;
        Files = 0;
        Entities = 0;
        Warnings = 0;
        OverallProgress = 0;
        ProgressText = "0%";
        EtaText = "Estimating…";
        CompletionMessage = "Preparing the analysis.";
        CurrentItem = "Preparing";
        Interlocked.Exchange(ref _eventsReceived, 0);
        Interlocked.Exchange(ref _uiUpdates, 0);
    }

    private void AddLog(string stage, LiveLogSeverity severity, string message)
    {
        var masked = SecretMasker.Mask(message);
        var entry = new LiveLogEntry(
            Interlocked.Increment(ref _logSequence),
            _timeProvider.GetUtcNow(),
            stage,
            severity,
            masked);

        AppendLogLineToWorkspace(entry);

        _dispatcher.Invoke(() =>
        {
            Log.Add(entry);
            while (Log.Count > MaxLogLines)
            {
                Log.RemoveAt(0);
            }

            if (Matches(entry))
            {
                VisibleLog.Add(entry);
            }
        });
    }

    private readonly ConcurrentQueue<string> _pendingDiskLogs = new();
    private int _isFlushingDiskLogs;

    private void AppendLogLineToWorkspace(LiveLogEntry entry)
    {
        if (string.IsNullOrWhiteSpace(LogsPath))
        {
            return;
        }

        var runId = _plan?.RunId.Value ?? "run";
        var line = $"{entry.Timestamp:O} [{runId}] [{entry.Severity}] [{entry.Stage}] {entry.Message}{Environment.NewLine}";
        _pendingDiskLogs.Enqueue(line);

        if (Interlocked.CompareExchange(ref _isFlushingDiskLogs, 1, 0) == 0)
        {
            var logsPath = LogsPath;
            _ = Task.Run(() => FlushDiskLogs(logsPath));
        }
    }

    private void FlushDiskLogs(string logsPath)
    {
        try
        {
            System.IO.Directory.CreateDirectory(logsPath);
            var sb = new System.Text.StringBuilder();
            while (_pendingDiskLogs.TryDequeue(out var line))
            {
                sb.Append(line);
            }
            if (sb.Length > 0)
            {
                System.IO.File.AppendAllText(System.IO.Path.Combine(logsPath, "run.log"), sb.ToString());
            }
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            // Disk logging failure never interrupts the live run UI.
        }
        finally
        {
            Volatile.Write(ref _isFlushingDiskLogs, 0);
            if (!_pendingDiskLogs.IsEmpty && Interlocked.CompareExchange(ref _isFlushingDiskLogs, 1, 0) == 0)
            {
                FlushDiskLogs(logsPath);
            }
        }
    }

    private void RebuildVisibleLog()
    {
        VisibleLog.Clear();
        foreach (var entry in Log.Where(Matches))
        {
            VisibleLog.Add(entry);
        }
    }

    private bool Matches(LiveLogEntry entry)
    {
        var stageOk = string.IsNullOrWhiteSpace(SelectedStageFilter)
            || string.Equals(SelectedStageFilter, "All stages", StringComparison.Ordinal)
            || string.Equals(entry.Stage, SelectedStageFilter, StringComparison.Ordinal);

        var severityOk = string.IsNullOrWhiteSpace(SelectedSeverityFilter)
            || string.Equals(SelectedSeverityFilter, "All", StringComparison.Ordinal)
            || string.Equals(entry.Severity.ToString(), SelectedSeverityFilter, StringComparison.Ordinal);

        return stageOk && severityOk;
    }

    private void StartFlushTimer()
    {
        _flushTimer ??= _timeProvider.CreateTimer(
            _ => FlushPending(),
            null,
            TimeSpan.FromMilliseconds(FlushIntervalMilliseconds),
            TimeSpan.FromMilliseconds(FlushIntervalMilliseconds));
    }

    private void StopFlushTimer()
    {
        _flushTimer?.Dispose();
        _flushTimer = null;
    }

    private void RaiseCommandStates()
    {
        OnPropertyChanged(nameof(CanPause));
        OnPropertyChanged(nameof(CanResumeRun));
        OnPropertyChanged(nameof(CanCancel));
        OnPropertyChanged(nameof(IsFinished));
        PauseCommand.NotifyCanExecuteChanged();
        ResumeRunCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
    }

    private static string FormatDuration(TimeSpan duration)
    {
        return duration.TotalHours >= 1
            ? duration.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture)
            : duration.ToString(@"mm\:ss", CultureInfo.InvariantCulture);
    }
}
