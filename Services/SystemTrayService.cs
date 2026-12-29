using System.Drawing;
using System.Windows.Forms;

namespace EyeCare.Services;

public sealed class SystemTrayService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _contextMenu;
    private readonly ToolStripMenuItem _pauseMenuItem;

    private bool _isPaused;
    private bool _disposed;

    public event Action? OpenSettingsRequested;
    public event Action<bool>? PauseStateChanged;
    public event Action? ExitRequested;

    public SystemTrayService()
    {
        _contextMenu = new ContextMenuStrip();

        _contextMenu.Items.Add(
            "Open Settings",
            null,
            (_, _) => OpenSettingsRequested?.Invoke()
        );

        _contextMenu.Items.Add(new ToolStripSeparator());

        _pauseMenuItem = new ToolStripMenuItem("Pause");
        _pauseMenuItem.Click += (_, _) => TogglePause();

        _contextMenu.Items.Add(_pauseMenuItem);
        _contextMenu.Items.Add(new ToolStripSeparator());

        _contextMenu.Items.Add(
            "Exit",
            null,
            (_, _) => ExitRequested?.Invoke()
        );

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "EyeCare",
            ContextMenuStrip = _contextMenu,
            Visible = true
        };

        _notifyIcon.DoubleClick +=
            (_, _) => OpenSettingsRequested?.Invoke();
    }

    private void TogglePause()
    {
        _isPaused = !_isPaused;

        _pauseMenuItem.Text = _isPaused
            ? "Resume"
            : "Pause";

        _notifyIcon.Text = _isPaused
            ? "EyeCare (Paused)"
            : "EyeCare";

        PauseStateChanged?.Invoke(_isPaused);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _contextMenu.Dispose();
    }
}