using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace EyeCare.Views;

public partial class ShortBreakWindow : Window
{
    private readonly TimeSpan _duration;
    private readonly bool _strictMode;

    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _stopwatch = new();

    private bool _canClose;

    public bool WasSkipped { get; private set; }

    private static readonly string[] Exercises =
    {
        "Look away from your screen and focus on a distant object.",
        "Close your eyes gently and relax.",
        "Blink slowly several times.",
        "Relax your shoulders and look into the distance."
    };

    public ShortBreakWindow(
        TimeSpan duration,
        bool strictMode)
    {
        InitializeComponent();

        _duration = duration;
        _strictMode = strictMode;

        InstructionText.Text =
            Exercises[Random.Shared.Next(Exercises.Length)];

        SkipButton.Visibility = strictMode
            ? Visibility.Collapsed
            : Visibility.Visible;

        BreakProgress.Maximum = duration.TotalSeconds;
        BreakProgress.Value = duration.TotalSeconds;

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(100)
        };

        _timer.Tick += OnTimerTick;

        Loaded += OnWindowLoaded;
        Closing += OnWindowClosing;
        Closed += OnWindowClosed;

        UpdateCountdown(_duration);
    }

    private void OnWindowLoaded(
        object sender, RoutedEventArgs e)
    {
        _stopwatch.Start();
        _timer.Start();
    }

    private void OnTimerTick(
        object? sender, EventArgs e)
    {
        TimeSpan remaining =
            _duration - _stopwatch.Elapsed;

        if (remaining <= TimeSpan.Zero)
        {
            UpdateCountdown(TimeSpan.Zero);
            FinishBreak(false);
            return;
        }

        UpdateCountdown(remaining);
    }

    private void UpdateCountdown(TimeSpan remaining)
    {
        int totalSeconds =
            (int)Math.Ceiling(remaining.TotalSeconds);

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        CountdownText.Text =
            $"{minutes:D2}:{seconds:D2}";

        BreakProgress.Value =
            Math.Max(0, remaining.TotalSeconds);
    }

    private void Skip_Click(
        object sender, RoutedEventArgs e)
    {
        if (!_strictMode)
            FinishBreak(true);
    }

    private void FinishBreak(bool skipped)
    {
        WasSkipped = skipped;
        _canClose = true;

        _timer.Stop();
        _stopwatch.Stop();

        Close();
    }

    private void OnWindowClosing(
        object? sender, CancelEventArgs e)
    {
        if (_canClose)
            return;

        if (_strictMode)
        {
            e.Cancel = true;
            return;
        }

        WasSkipped = true;
    }

    private void OnWindowClosed(
        object? sender, EventArgs e)
    {
        _timer.Stop();
        _stopwatch.Stop();

        _timer.Tick -= OnTimerTick;
    }
}