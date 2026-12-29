using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace EyeCare.Views;

public partial class LongBreakWindow : Window
{
    private readonly TimeSpan _duration;
    private readonly bool _strictMode;

    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _stopwatch = new();

    private bool _canClose;

    public bool WasSkipped { get; private set; }

    public LongBreakWindow(
        TimeSpan duration,
        bool strictMode)
    {
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(
                nameof(duration));

        InitializeComponent();

        _duration = duration;
        _strictMode = strictMode;

        SkipButton.Visibility = strictMode
            ? Visibility.Collapsed
            : Visibility.Visible;

        StrictModeText.Visibility = strictMode
            ? Visibility.Visible
            : Visibility.Collapsed;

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
        long totalSeconds =
            (long)Math.Ceiling(remaining.TotalSeconds);

        long minutes = totalSeconds / 60;
        long seconds = totalSeconds % 60;

        CountdownText.Text =
            $"{minutes:D2}:{seconds:D2}";

        double progress = Math.Clamp(
            remaining.TotalSeconds /
            _duration.TotalSeconds,
            0.0,
            1.0);

        DrawProgressArc(progress);
    }

    private void DrawProgressArc(double progress)
    {
        const double radius = 122;
        const double center = 125;

        if (progress <= 0)
        {
            ProgressArc.Data = Geometry.Empty;
            return;
        }

        if (progress >= 1)
        {
            ProgressArc.Data = new EllipseGeometry(
                new System.Windows.Point(center, center),
                radius,
                radius);

            return;
        }

        double angle =
            progress * 2 * Math.PI - Math.PI / 2;

        var startPoint = new System.Windows.Point(
            center,
            center - radius);

        var endPoint = new System.Windows.Point(
            center + radius * Math.Cos(angle),
            center + radius * Math.Sin(angle));

        var arc = new ArcSegment
        {
            Point = endPoint,
            Size = new System.Windows.Size(radius, radius),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = progress > 0.5
        };

        var figure = new PathFigure
        {
            StartPoint = startPoint,
            IsClosed = false
        };

        figure.Segments.Add(arc);

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);

        ProgressArc.Data = geometry;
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