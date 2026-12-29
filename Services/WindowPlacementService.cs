using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

using Screen = System.Windows.Forms.Screen;

namespace EyeCare.Services;

public static class WindowPlacementService
{
    private static readonly IntPtr HWND_TOPMOST =
        new(-1);

    private const uint SWP_NOACTIVATE = 0x0010;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint flags);

    public static void PlaceFullScreen(
        Window window,
        Screen screen)
    {
        var helper = new WindowInteropHelper(window);

        IntPtr handle = helper.EnsureHandle();

        var bounds = screen.Bounds;

        bool success = SetWindowPos(
            handle,
            HWND_TOPMOST,
            bounds.X,
            bounds.Y,
            bounds.Width,
            bounds.Height,
            SWP_NOACTIVATE);

        if (!success)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error());
        }
    }
}