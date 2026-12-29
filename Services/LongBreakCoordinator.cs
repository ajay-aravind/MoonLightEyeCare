using System.Diagnostics;
using System.Windows.Threading;
using EyeCare.Views;

using Screen = System.Windows.Forms.Screen;

namespace EyeCare.Services;

public sealed class LongBreakCoordinator : IDisposable
{
    private readonly List<LongBreakWindow> _windows = new();

    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _stopwatch = new();

    private TimeSpan _duration;

    private bool _strictMode;
    private bool _isRunning;
    private bool _disposed;

    public bool IsRunning => _isRunning;

    // Argument indicates whether the break was skipped.
    public event Action<bool>? BreakFinished;

    public LongBreakCoordinator()
    {
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(100)
        };

        _timer.Tick += OnTimerTick;
    }

    public void Start(
        TimeSpan duration,
        bool strictMode)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_isRunning)
            throw new InvalidOperationException(
                "A long break is already running.");

        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(
                nameof(duration));

        _duration = duration;
        _strictMode = strictMode;

        _isRunning = true;

        try
        {
            foreach (var screen in Screen.AllScreens)
            {
                CreateWindow(screen);
            }

            if (_windows.Count == 0)
            {
                throw new InvalidOperationException(
                    "No display monitors found.");
            }

            _stopwatch.Restart();
            _timer.Start();
        }
        catch
        {
            _isRunning = false;

            CloseAllWindows();

            throw;
        }
    }

    private void CreateWindow(Screen screen)
    {
        var window = new LongBreakWindow(
            _duration,
            _strictMode);

        window.SkipRequested += OnSkipRequested;

        _windows.Add(window);

        window.SourceInitialized += (_, _) =>
        {
            WindowPlacementService.PlaceFullScreen(
                window, screen);
        };

        window.Show();

        // Reapply placement after WPF has completed
        // its initial window layout.
        WindowPlacementService.PlaceFullScreen(
            window, screen);
    }

    private void OnTimerTick(
        object? sender, EventArgs e)
    {
        if (!_isRunning)
            return;

        TimeSpan remaining =
            _duration - _stopwatch.Elapsed;

        if (remaining <= TimeSpan.Zero)
        {
            FinishBreak(false);
            return;
        }

        foreach (var window in _windows)
        {
            window.UpdateCountdown(remaining);
        }
    }

    private void OnSkipRequested()
    {
        if (!_strictMode)
            FinishBreak(true);
    }

    private void FinishBreak(bool skipped)
    {
        if (!_isRunning)
            return;

        _isRunning = false;

        _timer.Stop();
        _stopwatch.Stop();

        CloseAllWindows();

        BreakFinished?.Invoke(skipped);
    }

    private void CloseAllWindows()
    {
        foreach (var window in _windows)
        {
            window.SkipRequested -= OnSkipRequested;

            window.CloseBreakWindow();
        }

        _windows.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _isRunning = false;

        _timer.Stop();
        _timer.Tick -= OnTimerTick;

        _stopwatch.Stop();

        CloseAllWindows();
    }
}