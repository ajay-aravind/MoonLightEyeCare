using System.Diagnostics;
using System.Windows;
using EyeCare.Models;
using EyeCare.Services;
using EyeCare.Views;

namespace EyeCare;

public partial class App : System.Windows.Application
{
    private SystemTrayService? _systemTray;
    private MainWindow? _settingsWindow;
    private BreakScheduler? _scheduler;
    private readonly SettingsService _settingsService = new();

    private SingleInstanceService? _singleInstance;

    private readonly WindowsStartupService
    _startupService = new();
    private LongBreakCoordinator? _longBreakCoordinator;

    

    private BreakSettings _settings = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        bool silentStartup = Array.Exists(
            e.Args,
            arg => string.Equals(
                arg,
                "--silent",
                StringComparison.OrdinalIgnoreCase));

        // Check before initializing any other services.
        _singleInstance = new SingleInstanceService();

        if (!_singleInstance.IsFirstInstance)
        {
            if (!silentStartup)
            {
                System.Windows.MessageBox.Show(
                    "EyeCare is already running in the system tray.",
                    "EyeCare",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            Shutdown();
            return;
        }
        _longBreakCoordinator = new LongBreakCoordinator();

        _longBreakCoordinator.BreakFinished +=
        OnLongBreakFinished;

        _settings = _settingsService.Load();

        _scheduler = new BreakScheduler(
            _settings,
            new WindowsIdleDetector());

        _scheduler.BreakRequested += OnBreakRequested;

        _systemTray = new SystemTrayService();

        _systemTray.OpenSettingsRequested +=
            () => Dispatcher.Invoke(OpenSettings);

        _systemTray.PauseStateChanged +=
            OnPauseStateChanged;

        _systemTray.ExitRequested +=
            () => Dispatcher.Invoke(() => Shutdown());

        _scheduler.Start();

        if (!silentStartup)
            OpenSettings();
    }

private void OnBreakRequested(BreakType breakType)
{
    Dispatcher.BeginInvoke(new Action(() =>
    {
        switch (breakType)
        {
            case BreakType.Short:
                ShowShortBreak();
                break;

            case BreakType.Long:
                ShowLongBreak();
                break;
        }
    }));
}

private void ShowLongBreak()
{
    try
    {
        _longBreakCoordinator!.Start(
            TimeSpan.FromMinutes(
                _settings.LongBreakDurationMinutes),
            _settings.StrictMode);
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(
            $"Failed to start long break: {ex}");

        _scheduler?.CompleteBreak();

        System.Windows.MessageBox.Show(
            $"Unable to display long break: {ex.Message}",
            "EyeCare",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}

private void ShowShortBreak()
{
    var window = new ShortBreakWindow(
        TimeSpan.FromSeconds(
            _settings.ShortBreakDurationSeconds),
        _settings.StrictMode);

    window.Closed += (_, _) =>
    {
        if (window.WasSkipped)
            _scheduler?.SkipBreak();
        else
            _scheduler?.CompleteBreak();
    };

    window.Show();
}

    private void OpenSettings()
{
    if (_settingsWindow == null)
    {
        _settingsWindow = new MainWindow(_settings);

        _settingsWindow.SettingsSaved += OnSettingsSaved;

        _settingsWindow.Closed +=
            (_, _) => _settingsWindow = null;

        _settingsWindow.Show();
    }
    else
    {
        if (_settingsWindow.WindowState == WindowState.Minimized)
        {
            _settingsWindow.WindowState = WindowState.Normal;
        }

        _settingsWindow.Activate();
    }
}

private void OnPauseStateChanged(bool isPaused)
{
    if (isPaused)
        _scheduler?.Pause();
    else
        _scheduler?.Resume();
}

private void OnSettingsSaved(BreakSettings settings)
{
    _startupService.SetEnabled(
        settings.StartWithWindows);

    _settingsService.Save(settings);

    _settings = settings;

    _scheduler?.UpdateSettings(settings);
}

protected override void OnExit(ExitEventArgs e)
{
    _scheduler?.Dispose();

    _longBreakCoordinator?.Dispose();

    _systemTray?.Dispose();

    _singleInstance?.Dispose();

    base.OnExit(e);
}

private void OnLongBreakFinished(bool wasSkipped)
{
    if (wasSkipped)
        _scheduler?.SkipBreak();
    else
        _scheduler?.CompleteBreak();
}
}