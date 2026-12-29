using System.Diagnostics;
using EyeCare.Models;

namespace EyeCare.Services;

public sealed class BreakScheduler : IDisposable
{
    private readonly object _lock = new();
    private readonly IIdleDetector _idleDetector;
    private readonly CancellationTokenSource _cts = new();

    private BreakSettings _settings;

    private TimeSpan _shortElapsed = TimeSpan.Zero;
    private TimeSpan _longElapsed = TimeSpan.Zero;

    private SchedulerState _state = SchedulerState.Paused;

    private Task? _worker;
    private bool _disposed;

    private long _lastTimestamp;

    private static readonly TimeSpan TickInterval =
        TimeSpan.FromSeconds(1);

    private static readonly TimeSpan MaximumTickGap =
        TimeSpan.FromSeconds(5);

    public event Action<BreakType>? BreakRequested;

    public BreakScheduler(
        BreakSettings settings,
        IIdleDetector idleDetector)
    {
        _settings = settings;
        _idleDetector = idleDetector;
    }

    public SchedulerState State
    {
        get
        {
            lock (_lock)
                return _state;
        }
    }

    public TimeSpan TimeUntilShortBreak
    {
        get
        {
            lock (_lock)
            {
                return Remaining(
                    TimeSpan.FromMinutes(
                        _settings.ShortBreakIntervalMinutes),
                    _shortElapsed);
            }
        }
    }

    public TimeSpan TimeUntilLongBreak
    {
        get
        {
            lock (_lock)
            {
                return Remaining(
                    TimeSpan.FromMinutes(
                        _settings.LongBreakIntervalMinutes),
                    _longElapsed);
            }
        }
    }

    public void Start()
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_worker != null)
                return;

            _state = SchedulerState.Running;
            _lastTimestamp = Stopwatch.GetTimestamp();

            _worker = Task.Run(RunAsync);
        }
    }

    private async Task RunAsync()
    {
        using var timer = new PeriodicTimer(TickInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(_cts.Token))
            {
                Tick();
            }
        }
        catch (OperationCanceledException)
            when (_cts.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    private void Tick()
    {
        BreakType? requestedBreak = null;

        lock (_lock)
        {
            if (_disposed)
                return;

            long now = Stopwatch.GetTimestamp();

            TimeSpan elapsed = Stopwatch.GetElapsedTime(
                _lastTimestamp, now);

            _lastTimestamp = now;

            if (_state != SchedulerState.Running)
                return;

            // Ignore unusually large gaps, such as
            // those caused by sleep or system suspension.
            if (elapsed > MaximumTickGap)
                elapsed = TimeSpan.Zero;

            if (_settings.DetectIdle)
            {
                TimeSpan idleTime = _idleDetector.GetIdleTime();

                TimeSpan shortDuration = TimeSpan.FromSeconds(
                    _settings.ShortBreakDurationSeconds);

                TimeSpan longDuration = TimeSpan.FromMinutes(
                    _settings.LongBreakDurationMinutes);

                if (idleTime >= longDuration)
                {
                    ResetBothCounters();
                    return;
                }

                if (idleTime >= shortDuration)
                {
                    _shortElapsed = TimeSpan.Zero;
                    return;
                }
            }

            _shortElapsed += elapsed;
            _longElapsed += elapsed;

            // Long breaks take priority.
            if (_longElapsed >= TimeSpan.FromMinutes(
                    _settings.LongBreakIntervalMinutes))
            {
                _state = SchedulerState.LongBreak;
                requestedBreak = BreakType.Long;
            }
            else if (_shortElapsed >= TimeSpan.FromMinutes(
                         _settings.ShortBreakIntervalMinutes))
            {
                _state = SchedulerState.ShortBreak;
                requestedBreak = BreakType.Short;
            }
        }

        // Never invoke external code while holding the lock.
        if (requestedBreak.HasValue)
        {
            BreakRequested?.Invoke(requestedBreak.Value);
        }
    }

    public void Pause()
    {
        lock (_lock)
        {
            if (_state == SchedulerState.Running)
                _state = SchedulerState.Paused;
        }
    }

    public void Resume()
    {
        lock (_lock)
        {
            if (_state != SchedulerState.Paused)
                return;

            _lastTimestamp = Stopwatch.GetTimestamp();
            _state = SchedulerState.Running;
        }
    }

    public void CompleteBreak()
    {
        lock (_lock)
        {
            switch (_state)
            {
                case SchedulerState.ShortBreak:
                    _shortElapsed = TimeSpan.Zero;
                    break;

                case SchedulerState.LongBreak:
                    ResetBothCounters();
                    break;

                default:
                    return;
            }

            _lastTimestamp = Stopwatch.GetTimestamp();
            _state = SchedulerState.Running;
        }
    }

    public void SkipBreak()
    {
        lock (_lock)
        {
            if (_settings.StrictMode)
                return;

            CompleteBreak();
        }
    }

    public void UpdateSettings(BreakSettings settings)
    {
        lock (_lock)
        {
            _settings = settings;
            ResetBothCounters();

            _lastTimestamp = Stopwatch.GetTimestamp();
        }
    }

    private void ResetBothCounters()
    {
        _shortElapsed = TimeSpan.Zero;
        _longElapsed = TimeSpan.Zero;
    }

    private static TimeSpan Remaining(
        TimeSpan interval, TimeSpan elapsed)
    {
        return elapsed >= interval
            ? TimeSpan.Zero
            : interval - elapsed;
    }

    public void Dispose()
    {
        Task? worker;

        lock (_lock)
        {
            if (_disposed)
                return;

            _disposed = true;
            worker = _worker;
        }

        _cts.Cancel();

        if (worker == null)
        {
            _cts.Dispose();
        }
        else
        {
            // Avoid blocking the UI thread during shutdown.
            _ = worker.ContinueWith(
                _ => _cts.Dispose(),
                TaskScheduler.Default);
        }
    }
}