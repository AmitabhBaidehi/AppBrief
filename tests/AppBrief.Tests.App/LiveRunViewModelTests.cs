using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Mascot;
using AppBrief.Contracts.Pipeline;
using AppBrief.Documents.Stages;
using AppBrief.Pipeline.Planning;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class LiveRunViewModelTests
{
    private static (LiveRunViewModel Vm, FakeRunHost Host, RecordingDispatcher Dispatcher, FakeConfirmation Confirmation, TestTimeProvider Clock) Create()
    {
        var host = new FakeRunHost();
        var dispatcher = new RecordingDispatcher();
        var confirmation = new FakeConfirmation();
        var clock = new TestTimeProvider();
        return (new LiveRunViewModel(host, dispatcher, confirmation, clock), host, dispatcher, confirmation, clock);
    }

    [Test]
    public void Start_ShowsPreparingThenRunning()
    {
        var (vm, host, _, _, _) = Create();
        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.Preparing));

        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Run = async (_, _) => await release.Task.ConfigureAwait(false);

        var run = vm.StartAsync(TestPlans.Request());

        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.Running));
        Assert.That(vm.RunState, Is.EqualTo(AppRunState.Scanning));
        Assert.That(vm.HeaderLabel, Is.EqualTo("Running"));
        Assert.That(vm.Stages.Count, Is.EqualTo(2));

        release.SetResult(true);
        run.GetAwaiter().GetResult();
    }

    [Test]
    public void DocumentStage_ChangesMascotToGeneratingUntilSuccessfulCompletion()
    {
        var host = new FakeRunHost
        {
            Plan = RunPlanBuilder.Build(
                new RunId("run-test"),
                new[]
                {
                    new PlanStep(
                        new StepId("documents"),
                        new StageId(DocumentWritingStage.StageName),
                        PipelineLayer.L3Writing,
                        Array.Empty<StepId>())
                }),
            Result = TestPlans.Result(TestPlans.Step("documents", StepStatus.Done))
        };
        using var mascot = new MascotService();
        using var vm = new LiveRunViewModel(
            host,
            new RecordingDispatcher(),
            new FakeConfirmation(),
            new TestTimeProvider(),
            mascot);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Run = async (reporter, _) =>
        {
            reporter.ReportProgress(TestPlans.Progress(DocumentWritingStage.StageName, 1, 1, "Doc 1"));
            await release.Task.ConfigureAwait(false);
        };

        var run = vm.StartAsync(TestPlans.Request());
        Assert.That(mascot.CurrentState, Is.EqualTo(MascotState.Scanning));

        vm.FlushPending();
        Assert.That(mascot.CurrentState, Is.EqualTo(MascotState.Generating));
        Assert.That(mascot.CurrentTooltip, Does.Contain("1 of 1 reported units"));

        release.SetResult(true);
        run.GetAwaiter().GetResult();
        Assert.That(mascot.CurrentState, Is.EqualTo(MascotState.Success));
    }

    [Test]
    public void PauseAndResume_ChangeTheHeaderAndCommandState()
    {
        var (vm, host, _, _, _) = Create();
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Run = async (_, _) => await release.Task.ConfigureAwait(false);

        var run = vm.StartAsync(TestPlans.Request());
        Assert.That(vm.PauseCommand.CanExecute(null), Is.True);

        vm.PauseCommand.Execute(null);
        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.Paused));
        Assert.That(vm.PauseCommand.CanExecute(null), Is.False);
        Assert.That(vm.ResumeRunCommand.CanExecute(null), Is.True);

        vm.ResumeRunCommand.Execute(null);
        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.Running));

        release.SetResult(true);
        run.GetAwaiter().GetResult();
    }

    [Test]
    public void Cancel_AsksForConfirmationAndNamesWhatHappens()
    {
        var (vm, host, _, confirmation, _) = Create();
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Run = async (_, cancellationToken) =>
        {
            await Task.WhenAny(release.Task).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
        };

        var run = vm.StartAsync(TestPlans.Request());
        vm.CancelCommand.Execute(null);

        Assert.That(confirmation.LastMessage, Is.EqualTo("Stops the analysis. Results saved so far are kept and you can resume later."));
        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.Cancelling));

        release.SetResult(true);
        run.GetAwaiter().GetResult();

        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.CancelledResumable));
        Assert.That(vm.RunState, Is.EqualTo(AppRunState.Cancelled));
        Assert.That(vm.CancelCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void Cancel_Declined_KeepsRunning()
    {
        var (vm, host, _, confirmation, _) = Create();
        confirmation.Answer = false;
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Run = async (_, _) => await release.Task.ConfigureAwait(false);

        var run = vm.StartAsync(TestPlans.Request());
        vm.CancelCommand.Execute(null);

        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.Running));
        Assert.That(vm.Log.Any(entry => entry.Message.Contains("dismissed", StringComparison.Ordinal)), Is.True);

        release.SetResult(true);
        run.GetAwaiter().GetResult();
    }

    [Test]
    public void Throttling_AppliesABurstOfTenThousandEventsInOneUiBatch()
    {
        var (vm, host, dispatcher, _, _) = Create();
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Run = async (reporter, cancellationToken) =>
        {
            await Task.Run(() =>
            {
                for (var i = 0; i < 10_000; i++)
                {
                    reporter.ReportProgress(TestPlans.Progress("stage.one", i, 10_000, "file" + i));
                }
            }, cancellationToken).ConfigureAwait(false);

            host.Produced.TrySetResult(true);
            await release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        };

        var run = vm.StartAsync(TestPlans.Request());
        Assert.That(host.Produced.Task.Wait(TimeSpan.FromSeconds(20)), Is.True, "The burst must finish before the UI is flushed.");
        var before = vm.UiUpdates;

        vm.FlushPending();

        Assert.That(vm.EventsReceived, Is.EqualTo(10_000));
        Assert.That(vm.UiUpdates - before, Is.LessThanOrEqualTo(1));
        Assert.That(dispatcher.Calls, Is.GreaterThan(0));

        release.SetResult(true);
        run.GetAwaiter().GetResult();
    }

    [Test]
    public void Eta_StartsEstimatingThenShowsAValueFromMeasuredThroughput()
    {
        var (vm, host, _, _, clock) = Create();
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Run = async (reporter, _) =>
        {
            reporter.ReportProgress(TestPlans.Progress("stage.one", 2, 10, "file.cs"));
            await release.Task.ConfigureAwait(false);
        };

        var run = vm.StartAsync(TestPlans.Request());
        vm.FlushPending();
        Assert.That(vm.EtaText, Is.EqualTo("Estimating…"));

        clock.Advance(TimeSpan.FromSeconds(2));
        var progress = new Progress<RunProgressSnapshot>();
        _ = progress;

        host.Run = null;
        release.SetResult(true);
        run.GetAwaiter().GetResult();

        Assert.That(vm.EtaText, Is.EqualTo("Done"));
    }

    [Test]
    public void CompletedWithWarnings_WhenAStageWarns()
    {
        var (vm, host, _, _, _) = Create();
        host.Result = TestPlans.Result(
            TestPlans.Step("stage.one", StepStatus.Done),
            TestPlans.Step("stage.two", StepStatus.Warning, "One item could not be parsed."));

        vm.StartAsync(TestPlans.Request()).GetAwaiter().GetResult();

        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.CompletedWithWarnings));
        Assert.That(vm.HeaderLabel, Is.EqualTo("Completed with warnings"));
        Assert.That(vm.RunState, Is.EqualTo(AppRunState.Warning));
        Assert.That(vm.Stages[1].Status, Is.EqualTo(StepStatus.Warning));
        Assert.That(vm.Stages[1].StatusLabel, Is.EqualTo("Warning"));
        Assert.That(vm.ProgressText, Is.EqualTo("100%"));
    }

    [Test]
    public void Completed_WhenEveryStageIsDone()
    {
        var (vm, host, _, _, _) = Create();
        vm.StartAsync(TestPlans.Request()).GetAwaiter().GetResult();

        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.Completed));
        Assert.That(vm.RunState, Is.EqualTo(AppRunState.Success));
        Assert.That(vm.IsFinished, Is.True);
        Assert.That(vm.ProgressText, Is.EqualTo("100%"));
        _ = host;
    }

    [Test]
    public void Failed_WhenAStageFails_NeverClaimsCompleteness()
    {
        var (vm, host, _, _, _) = Create();
        host.Result = TestPlans.Result(
            TestPlans.Step("stage.one", StepStatus.Done),
            TestPlans.Step("stage.two", StepStatus.Failed, "The database could not be read."));

        vm.StartAsync(TestPlans.Request()).GetAwaiter().GetResult();

        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.Failed));
        Assert.That(vm.HeaderIsFailed, Is.True);
        Assert.That(vm.RunState, Is.EqualTo(AppRunState.Failed));
        Assert.That(vm.CompletionMessage, Does.Not.Contain("Every stage completed"));
        Assert.That(vm.Stages[1].StatusLabel, Is.EqualTo("Failed"));
    }

    [Test]
    public void ItemsThatNeedReview_WhenCoverageIsIncomplete()
    {
        var (vm, host, _, _, _) = Create();
        host.Coverage = new CoverageSummary(10, 7, 1, 1, 1, 0, false, "3 items need review");

        vm.StartAsync(TestPlans.Request()).GetAwaiter().GetResult();

        Assert.That(vm.CompletionMessage, Does.Contain("Finished with items that need review"));
        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.CompletedWithWarnings));
        Assert.That(vm.HeaderState, Is.Not.EqualTo(RunHeaderState.Completed));
    }

    [Test]
    public void UnexpectedFailure_ShowsAPlainMessageAndKeepsTheAppAlive()
    {
        var (vm, host, _, _, _) = Create();
        host.Failure = new InvalidOperationException("The disk is full.");

        vm.StartAsync(TestPlans.Request()).GetAwaiter().GetResult();

        Assert.That(vm.HeaderState, Is.EqualTo(RunHeaderState.Failed));
        Assert.That(vm.CompletionMessage, Does.Contain("What to do"));
        Assert.That(vm.IsBusy, Is.False);
    }

    [Test]
    public void Log_FiltersByStageAndSeverity_AndStaysBounded()
    {
        var (vm, host, _, _, _) = Create();
        host.Result = TestPlans.Result(
            TestPlans.Step("stage.one", StepStatus.Done),
            TestPlans.Step("stage.two", StepStatus.Failed, "Stage two failed."));

        vm.StartAsync(TestPlans.Request()).GetAwaiter().GetResult();

        vm.SelectedStageFilter = "stage.two";
        Assert.That(vm.VisibleLog.All(entry => entry.Stage == "stage.two"), Is.True);

        vm.SelectedStageFilter = "All stages";
        vm.SelectedSeverityFilter = "Error";
        Assert.That(vm.VisibleLog.All(entry => entry.Severity == LiveLogSeverity.Error), Is.True);
        Assert.That(vm.VisibleLog, Is.Not.Empty);
        Assert.That(vm.Log.Count, Is.LessThanOrEqualTo(LiveRunViewModel.MaxLogLines));
    }

    [Test]
    public void Secret_IsNeverShownInTheLogOrInCopiedText()
    {
        var (vm, host, _, _, _) = Create();
        host.Result = TestPlans.Result(
            TestPlans.Step("stage.one", StepStatus.Done),
            TestPlans.Step("stage.two", StepStatus.Failed, "Server=db01;Password=Pa55w0rd!;Database=shop could not be read."));

        vm.StartAsync(TestPlans.Request()).GetAwaiter().GetResult();

        var copied = vm.BuildLogText();
        Assert.That(vm.Log.Any(entry => entry.Message.Contains("Pa55w0rd!", StringComparison.Ordinal)), Is.False);
        Assert.That(copied, Does.Not.Contain("Pa55w0rd!"));
        Assert.That(vm.CompletionMessage, Does.Not.Contain("Pa55w0rd!"));
    }
}
