using System.ComponentModel;
using AppBrief.App.Services;
using AppBrief.Contracts.Mascot;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class MascotServiceTests
{
    [Test]
    public void NewServiceStartsIdleWithoutTooltip()
    {
        using var service = new MascotService();

        Assert.That(service.CurrentState, Is.EqualTo(MascotState.Idle));
        Assert.That(service.CurrentTooltip, Is.Null);
    }

    [Test]
    public void SetStateUpdatesStateAndNotifiesObservers()
    {
        using var service = new MascotService();
        var changed = new List<string?>();
        service.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        service.SetState(MascotState.Scanning, "Scanning application files.");

        Assert.That(service.CurrentState, Is.EqualTo(MascotState.Scanning));
        Assert.That(service.CurrentTooltip, Is.EqualTo("Scanning application files."));
        Assert.That(changed, Is.EqualTo(new[] { nameof(service.CurrentState), nameof(service.CurrentTooltip) }));
    }

    [Test]
    public void SetStateClearsBlankTooltipAndDoesNotNotifyForUnchangedValues()
    {
        using var service = new MascotService();
        service.SetState(MascotState.Warning, "Review needed.");
        var notifications = 0;
        service.PropertyChanged += (_, _) => notifications++;

        service.SetState(MascotState.Warning, "   ");
        service.SetState(MascotState.Warning);

        Assert.That(service.CurrentTooltip, Is.Null);
        Assert.That(notifications, Is.EqualTo(1));
    }

    [Test]
    public void SetStateRejectsUndefinedStates()
    {
        using var service = new MascotService();

        Assert.Throws<ArgumentOutOfRangeException>(() => service.SetState((MascotState)999));
        Assert.That(service.CurrentState, Is.EqualTo(MascotState.Idle));
    }

    [Test]
    public void InactivityTimerRunsRandomIdleAndUserActivityRestoresIdle()
    {
        var clock = new ManualTimeProvider();
        using var service = new MascotService(clock, new RecordingDispatcher());

        clock.Timer!.Fire();
        Assert.That(service.CurrentState, Is.EqualTo(MascotState.RandomIdle));
        Assert.That(service.CurrentTooltip, Is.Not.Null.And.Not.Empty);

        service.NotifyUserActivity();

        Assert.That(service.CurrentState, Is.EqualTo(MascotState.Idle));
        Assert.That(service.CurrentTooltip, Is.Null);
    }

    [Test]
    public void InactivityTimerCannotReplaceAnActiveOperationState()
    {
        var clock = new ManualTimeProvider();
        using var service = new MascotService(clock, new RecordingDispatcher());
        service.SetState(MascotState.Scanning, "Scanning.");

        clock.Timer!.Fire();

        Assert.That(service.CurrentState, Is.EqualTo(MascotState.Scanning));
        Assert.That(service.CurrentTooltip, Is.EqualTo("Scanning."));
    }

    [Test]
    public void RandomIdleReturnsToIdleAfterTwoSeconds()
    {
        var clock = new ManualTimeProvider();
        using var service = new MascotService(clock, new RecordingDispatcher());

        Assert.That(clock.Timer!.DueTime, Is.InRange(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(30)));
        clock.Timer.Fire();
        Assert.That(service.CurrentState, Is.EqualTo(MascotState.RandomIdle));
        Assert.That(clock.Timer.DueTime, Is.EqualTo(TimeSpan.FromSeconds(2)));

        clock.Timer.Fire();

        Assert.That(service.CurrentState, Is.EqualTo(MascotState.Idle));
        Assert.That(service.CurrentTooltip, Is.Null);
    }

    [Test]
    public void GreetingIsAccessibleAndDoesNotReplaceAnAttentionState()
    {
        using var service = new MascotService();

        service.PerformGreeting();
        Assert.That(service.CurrentState, Is.EqualTo(MascotState.RandomIdle));
        Assert.That(service.CurrentIdleGesture, Is.EqualTo(MascotIdleGesture.Wave));
        Assert.That(service.CurrentTooltip, Is.EqualTo("Hello! Ready when you are."));

        service.SetState(MascotState.Warning, "Review needed.");
        service.PerformGreeting();

        Assert.That(service.CurrentState, Is.EqualTo(MascotState.Warning));
        Assert.That(service.CurrentTooltip, Is.EqualTo("Review needed."));
    }

    [Test]
    public void HidingDuringRandomIdleStopsTheGestureAndInactivityTimer()
    {
        var clock = new ManualTimeProvider();
        using var service = new MascotService(clock, new RecordingDispatcher());
        clock.Timer!.Fire();
        Assert.That(service.CurrentState, Is.EqualTo(MascotState.RandomIdle));

        service.IsVisible = false;

        Assert.That(service.CurrentState, Is.EqualTo(MascotState.Idle));
        Assert.That(service.IsVisible, Is.False);
        Assert.That(clock.Timer.DueTime, Is.EqualTo(Timeout.InfiniteTimeSpan));
    }

    [Test]
    public void DisposeReleasesInactivityTimerAndRejectsFurtherUpdates()
    {
        var clock = new ManualTimeProvider();
        var service = new MascotService(clock, new RecordingDispatcher());
        var timer = clock.Timer!;

        service.Dispose();

        Assert.That(timer.IsDisposed, Is.True);
        Assert.Throws<ObjectDisposedException>(() => service.NotifyUserActivity());
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        public ManualTimer? Timer { get; private set; }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Timer = new ManualTimer(callback, state);
            Timer.Change(dueTime, period);
            return Timer;
        }
    }

    private sealed class ManualTimer(TimerCallback callback, object? state) : ITimer
    {
        private TimeSpan _dueTime = Timeout.InfiniteTimeSpan;

        public bool IsDisposed { get; private set; }

        public TimeSpan DueTime => _dueTime;

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _ = period;
            _dueTime = dueTime;
            return !IsDisposed;
        }

        public void Fire()
        {
            if (!IsDisposed && _dueTime != Timeout.InfiniteTimeSpan)
            {
                _dueTime = Timeout.InfiniteTimeSpan;
                callback(state);
            }
        }

        public void Dispose() => IsDisposed = true;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
