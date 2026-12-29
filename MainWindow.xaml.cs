using System.Windows;
using EyeCare.Models;

namespace EyeCare;

public partial class MainWindow : Window
{
    public event Action<BreakSettings>? SettingsSaved;

    public MainWindow(BreakSettings settings)
    {
        InitializeComponent();
        LoadSettings(settings);
    }

    private void LoadSettings(BreakSettings settings)
    {
        ShortIntervalInput.Text =
            settings.ShortBreakIntervalMinutes.ToString();

        ShortDurationInput.Text =
            settings.ShortBreakDurationSeconds.ToString();

        LongIntervalInput.Text =
            settings.LongBreakIntervalMinutes.ToString();

        LongDurationInput.Text =
            settings.LongBreakDurationMinutes.ToString();

        StrictModeInput.IsChecked = settings.StrictMode;
        DetectIdleInput.IsChecked = settings.DetectIdle;
        StartWithWindowsInput.IsChecked =
            settings.StartWithWindows;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadPositiveInt(
                ShortIntervalInput.Text, out int shortInterval)
            || !TryReadPositiveInt(
                ShortDurationInput.Text, out int shortDuration)
            || !TryReadPositiveInt(
                LongIntervalInput.Text, out int longInterval)
            || !TryReadPositiveInt(
                LongDurationInput.Text, out int longDuration))
        {
            ShowError("All intervals and durations must be positive integers.");
            return;
        }

        if (shortDuration >= shortInterval * 60L)
        {
            ShowError("Short break duration must be less than its interval.");
            return;
        }

        if (longDuration >= longInterval)
        {
            ShowError("Long break duration must be less than its interval.");
            return;
        }

        var settings = new BreakSettings
        {
            ShortBreakIntervalMinutes = shortInterval,
            ShortBreakDurationSeconds = shortDuration,
            LongBreakIntervalMinutes = longInterval,
            LongBreakDurationMinutes = longDuration,

            StrictMode = StrictModeInput.IsChecked == true,
            DetectIdle = DetectIdleInput.IsChecked == true,
            StartWithWindows =
                StartWithWindowsInput.IsChecked == true
        };

        try
        {
            SettingsSaved?.Invoke(settings);

            Close();
        }
        catch (Exception ex) when (
            ex is System.IO.IOException ||
            ex is UnauthorizedAccessException ||
            ex is ArgumentException ||
            ex is System.Security.SecurityException ||
            ex is InvalidOperationException)
        {
            System.Windows.MessageBox.Show(
                this,
                $"Failed to save settings: {ex.Message}",
                "EyeCare",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private static bool TryReadPositiveInt(
        string text, out int value)
    {
        return int.TryParse(text, out value) && value > 0;
    }

    private void ShowError(string message)
    {
        System.Windows.MessageBox.Show(
            this,
            message,
            "Invalid settings",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}