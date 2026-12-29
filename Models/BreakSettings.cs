namespace EyeCare.Models;

public sealed class BreakSettings
{
    public int ShortBreakIntervalMinutes { get; set; } = 10;
    public int ShortBreakDurationSeconds { get; set; } = 10;

    public int LongBreakIntervalMinutes { get; set; } = 60;
    public int LongBreakDurationMinutes { get; set; } = 5;

    public bool StrictMode { get; set; } = false;
    public bool DetectIdle { get; set; } = true;
    public bool StartWithWindows { get; set; } = false;
}