using Microsoft.Win32;

namespace EyeCare.Services;

public sealed class WindowsStartupService
{
    private const string RegistryPath =
        @"Software\Microsoft\Windows\CurrentVersion\Run";

    private const string ApplicationName = "EyeCare";

    public void SetEnabled(bool enabled)
    {
        using RegistryKey key =
            Registry.CurrentUser.CreateSubKey(RegistryPath)
            ?? throw new InvalidOperationException(
                "Unable to open startup registry key.");

        if (enabled)
        {
            string executablePath =
                Environment.ProcessPath
                ?? throw new InvalidOperationException(
                    "Unable to determine executable path.");

            string command = $"\"{executablePath}\" --silent";

            key.SetValue(
                ApplicationName,
                command,
                RegistryValueKind.String);
        }
        else
        {
            key.DeleteValue(
                ApplicationName,
                throwOnMissingValue: false);
        }
    }

    public bool IsEnabled()
    {
        using RegistryKey? key =
            Registry.CurrentUser.OpenSubKey(RegistryPath);

        return key?.GetValue(ApplicationName) is string;
    }
}