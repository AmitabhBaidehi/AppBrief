using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Pipeline;
using AppBrief.Extractors.Database.Connection;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;

namespace AppBrief.App.Run;

/// <summary>
/// What the user asked to analyse (FR-PRG-01).
/// </summary>
/// <param name="WorkspaceRoot">Project folder where facts, logs and outputs live.</param>
/// <param name="ProjectName">Project name.</param>
/// <param name="SourceRoot">Source code root, when one is valid.</param>
/// <param name="Database">Database options, when a connection was tested.</param>
/// <param name="DatabaseName">Database chosen for the run.</param>
/// <param name="SelectedDocumentIds">Documents selected for this run; null preserves the all-supported default for existing callers.</param>
/// <param name="SkipExtractionIfFactsExist">When true and the workspace already has extracted facts, skips L0-L2 extraction stages.</param>
public sealed record RunRequest(
    string WorkspaceRoot,
    string ProjectName,
    string? SourceRoot,
    SqlConnectionOptions? Database,
    string? DatabaseName,
    IReadOnlySet<int>? SelectedDocumentIds = null,
    bool SkipExtractionIfFactsExist = false);

/// <summary>
/// Overall run state exposed for later UI features such as a status companion (hook only).
/// </summary>
public enum AppRunState
{
    /// <summary>Nothing is running.</summary>
    Idle,

    /// <summary>Work is in progress.</summary>
    Scanning,

    /// <summary>Finished with warnings or items that need review.</summary>
    Warning,

    /// <summary>Finished cleanly.</summary>
    Success,

    /// <summary>Finished with a failed stage.</summary>
    Failed,

    /// <summary>Stopped by the user.</summary>
    Cancelled
}

/// <summary>
/// Header state of the Live run screen (FR-PRG-06).
/// </summary>
public enum RunHeaderState
{
    Preparing,
    Running,
    Paused,
    Cancelling,
    CancelledResumable,
    Completed,
    CompletedWithWarnings,
    Failed
}

/// <summary>
/// Severity shown in the live log (FR-PRG-04).
/// </summary>
public enum LiveLogSeverity
{
    Info,
    Warning,
    Error
}

/// <summary>
/// One live log line.
/// </summary>
/// <param name="Sequence">Monotonic sequence number.</param>
/// <param name="Timestamp">When the line was produced.</param>
/// <param name="Stage">Stage name, or "Run" for run-level lines.</param>
/// <param name="Severity">Line severity.</param>
/// <param name="Message">Secret-masked message.</param>
public sealed record LiveLogEntry(long Sequence, DateTimeOffset Timestamp, string Stage, LiveLogSeverity Severity, string Message)
{
    /// <summary>Gets the severity label shown in the log.</summary>
    public string SeverityLabel => Severity switch
    {
        LiveLogSeverity.Error => "✖ Error",
        LiveLogSeverity.Warning => "▲ Warning",
        _ => "· Info"
    };

    /// <summary>Gets the time shown in the log.</summary>
    public string TimeLabel => Timestamp.ToLocalTime().ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>
/// A row in the stage list (FR-PRG-02).
/// </summary>
public sealed partial class LiveStageRow : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
{
    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    private StepStatus _status = StepStatus.Queued;

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    private string _currentItem = "Waiting";

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    private string _elapsedText = "—";

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    private string _detail = string.Empty;

    /// <summary>
    /// Initializes a stage row.
    /// </summary>
    /// <param name="stepId">Plan step identifier.</param>
    /// <param name="name">Stage name.</param>
    /// <param name="layer">Pipeline layer.</param>
    public LiveStageRow(StepId stepId, string name, PipelineLayer layer)
    {
        StepId = stepId;
        Name = name;
        Layer = layer;
    }

    /// <summary>Gets the plan step identifier.</summary>
    public StepId StepId { get; }

    /// <summary>Gets the stage name.</summary>
    public string Name { get; }

    /// <summary>Gets the pipeline layer label.</summary>
    public string LayerLabel { get; } = string.Empty;

    /// <summary>Gets the layer.</summary>
    public PipelineLayer Layer { get; }

    /// <summary>Gets the status label shown next to the icon (never colour alone, UI-02).</summary>
    public string StatusLabel => Status switch
    {
        StepStatus.Queued => "Queued",
        StepStatus.Running => "Running",
        StepStatus.Done => "Done",
        StepStatus.Warning => "Warning",
        StepStatus.Failed => "Failed",
        StepStatus.Skipped => "Skipped",
        StepStatus.Cancelled => "Cancelled",
        _ => "Not verified"
    };

    /// <summary>Gets a value indicating whether the row completed without problems.</summary>
    public bool IsGood => Status == StepStatus.Done;

    partial void OnStatusChanged(StepStatus value)
    {
        OnPropertyChanged(nameof(StatusLabel));
        OnPropertyChanged(nameof(IsGood));
    }
}

/// <summary>
/// A produced document or diagram (FR-PRG-05). Fed by engine artifact events when they exist.
/// </summary>
/// <param name="Name">Artifact name.</param>
/// <param name="IsNew">True when produced during this run.</param>
public sealed record ArtifactRow(string Name, bool IsNew);

/// <summary>
/// Carries the request that the user started.
/// </summary>
public sealed class RunRequestedEventArgs : EventArgs
{
    /// <summary>Initializes the event arguments.</summary>
    /// <param name="request">The run request.</param>
    public RunRequestedEventArgs(RunRequest request)
    {
        Request = request ?? throw new ArgumentNullException(nameof(request));
    }

    /// <summary>Gets the run request.</summary>
    public RunRequest Request { get; }
}

/// <summary>
/// Interface for building and running a plan (implemented by the real host, faked in tests).
/// </summary>
public interface IRunHost
{
    /// <summary>Gets a value indicating whether the last run can be resumed.</summary>
    bool CanResume { get; }

    /// <summary>Builds the plan for the request.</summary>
    /// <param name="request">Run request.</param>
    /// <returns>The plan.</returns>
    RunPlan CreatePlan(RunRequest request);

    /// <summary>Runs a plan.</summary>
    /// <param name="plan">Plan to run.</param>
    /// <param name="reporter">Progress reporter.</param>
    /// <param name="pauseToken">Pause token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The execution result.</returns>
    Task<RunExecutionResult> ExecuteAsync(RunPlan plan, IRunProgressReporter reporter, PipelinePauseTokenSource pauseToken, CancellationToken cancellationToken);

    /// <summary>Resumes the last run.</summary>
    /// <param name="reporter">Progress reporter.</param>
    /// <param name="pauseToken">Pause token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The execution result.</returns>
    Task<RunExecutionResult> ResumeAsync(IRunProgressReporter reporter, PipelinePauseTokenSource pauseToken, CancellationToken cancellationToken);

    /// <summary>Reads the coverage summary of the workspace.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The coverage summary.</returns>
    Task<CoverageSummary> ReadCoverageAsync(CancellationToken cancellationToken);

    /// <summary>Gets the folder holding the full run log.</summary>
    /// <param name="workspaceRoot">Workspace root.</param>
    /// <returns>Absolute log folder path.</returns>
    string LogsDirectory(string workspaceRoot);
}

/// <summary>
/// Marshals callbacks onto the UI thread (all collections are updated through this, UI-04).
/// </summary>
public interface IUiDispatcher
{
    /// <summary>Runs an action on the UI thread.</summary>
    /// <param name="action">Action to run.</param>
    void Invoke(Action action);
}

/// <inheritdoc />
public sealed class WpfDispatcher : IUiDispatcher
{
    /// <inheritdoc />
    public void Invoke(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            action();
            return;
        }

        dispatcher.Invoke(action);
    }
}

/// <summary>
/// Asks the user to confirm a destructive action (UI-06).
/// </summary>
public interface IConfirmationService
{
    /// <summary>Asks for confirmation.</summary>
    /// <param name="title">Dialog title.</param>
    /// <param name="message">What will happen.</param>
    /// <returns>True when the user confirmed.</returns>
    bool Confirm(string title, string message);
}

/// <inheritdoc />
public sealed class MessageBoxConfirmationService : IConfirmationService
{
    /// <inheritdoc />
    public bool Confirm(string title, string message)
    {
        return System.Windows.MessageBox.Show(
            message,
            title,
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning,
            System.Windows.MessageBoxResult.No) == System.Windows.MessageBoxResult.Yes;
    }
}
