using System.Runtime.InteropServices;
using System.ComponentModel;

namespace EyeCare.Services;

public sealed class WindowsIdleDetector : IIdleDetector
{
    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO
    {
        public uint cbSize;
        public uint dwTime;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(
        ref LASTINPUTINFO info);

    public TimeSpan GetIdleTime()
    {
        var info = new LASTINPUTINFO
        {
            cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>()
        };

        if (!GetLastInputInfo(ref info))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error());
        }

        uint currentTick = unchecked(
            (uint)Environment.TickCount);

        uint idleMilliseconds = unchecked(
            currentTick - info.dwTime);

        return TimeSpan.FromMilliseconds(idleMilliseconds);
    }
}