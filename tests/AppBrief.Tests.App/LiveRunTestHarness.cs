using System.IO;
using AppBrief.App.Run;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Pipeline;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;

namespace AppBrief.Tests.App;

/// <summary>
/// Time provider whose clock only moves when a test moves it.
/// </summary>
internal sealed class TestTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public int TimersCreated { get; private set; }

    public void Advance(TimeSpan delta) => _now += delta;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        _ = callback;
        _ = state;
        _ = dueTime;
        _ = period;
        TimersCreated++;
        return new NoopTimer();
    }

    private sealed class NoopTimer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

/// <summary>
/// Dispatcher that runs inline and counts how many UI batches were applied.
/// </summary>
internal sealed class RecordingDispatcher : IUiDispatcher
{
    public int Calls { get; private set; }

    public void Invoke(Action action)
    {
        Calls++;
        action();
    }
}

/// <summary>
/// Confirmation service whose answer the test decides.
/// </summary>
internal sealed class FakeConfirmation : IConfirmationService
{
    public bool Answer { get; set; } = true;

    public string? LastMessage { get; private set; }

    public bool Confirm(string title, string message)
    {
        _ = title;
        LastMessage = message;
        return Answer;
    }
}

/// <summary>
/// Run host that lets a test push progress from any thread and decide the outcome.
/// </summary>
internal sealed class FakeRunHost : IRunHost
{
    public RunPlan? Plan { get; set; }

    public RunExecutionResult? Result { get; set; }

    public CoverageSummary Coverage { get; set; } = new(0, 0, 0, 0, 0, 0, true, "Complete");

    public Exception? Failure { get; set; }

    public Func<IRunProgressReporter, CancellationToken, Task>? Run { get; set; }

    public bool CanResume { get; set; }

    public TaskCompletionSource<bool> Produced { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int Executions { get; private set; }

    public RunRequest? LastRequest { get; private set; }

    public RunPlan CreatePlan(RunRequest request)
    {
        LastRequest = request;
        return Plan ??= TestPlans.TwoStages();
    }

    public async Task<RunExecutionResult> ExecuteAsync(RunPlan plan, IRunProgressReporter reporter, PipelinePauseTokenSource pauseToken, CancellationToken cancellationToken)
    {
        _ = plan;
        _ = pauseToken;
        Executions++;

        if (Failure is not null)
        {
            throw Failure;
        }

        if (Run is not null)
        {
            await Run(reporter, cancellationToken).ConfigureAwait(false);
        }

        return Result ?? TestPlans.CompletedResult();
    }

    public Task<RunExecutionResult> ResumeAsync(IRunProgressReporter reporter, PipelinePauseTokenSource pauseToken, CancellationToken cancellationToken)
    {
        _ = reporter;
        _ = pauseToken;
        _ = cancellationToken;
        throw new InvalidOperationException("Resume is not used in these tests.");
    }

    public Task<CoverageSummary> ReadCoverageAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(Coverage);
    }

    public string LogsDirectory(string workspaceRoot) => Path.Combine(workspaceRoot, "logs");
}

internal static class TestPlans
{
    public static RunRequest Request() => new(
        Path.Combine(Path.GetTempPath(), "appbrief-live-run"),
        "Sample",
        null,
        null,
        null);

    public static RunPlan TwoStages()
    {
        var steps = new List<PlanStep>
        {
            new(new StepId("stage.one"), new StageId("stage.one"), PipelineLayer.L1FactExtraction, Array.Empty<StepId>()),
            new(new StepId("stage.two"), new StageId("stage.two"), PipelineLayer.L1FactExtraction, new[] { new StepId("stage.one") })
        };

        return RunPlanBuilder.Build(new RunId("run-test"), steps);
    }

    public static StepExecutionResult Step(string id, StepStatus status, string? reason = null) =>
        new(new StepId(id), status, Array.Empty<WorkUnitResult>(), TimeSpan.FromSeconds(2), reason);

    public static RunExecutionResult Result(params StepExecutionResult[] steps) =>
        new(new RunId("run-test"), RunStatus.Completed, steps, TimeSpan.FromSeconds(4));

    public static RunExecutionResult CompletedResult() => Result(
        Step("stage.one", StepStatus.Done),
        Step("stage.two", StepStatus.Done));

    public static RunProgressSnapshot Progress(string stage, int completed, int total, string item) =>
        new(stage, completed, total, item);
}
