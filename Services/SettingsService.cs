using System.Diagnostics;
using System.IO;
using System.Text.Json;
using EyeCare.Models;

namespace EyeCare.Services;

public sealed class SettingsService
{
    private readonly string _settingsDirectory;
    private readonly string _settingsFilePath;

    private static readonly JsonSerializerOptions JsonOptions =
        new()
        {
            WriteIndented = true
        };

    public SettingsService()
    {
        _settingsDirectory = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "EyeCare");

        _settingsFilePath = Path.Combine(
            _settingsDirectory,
            "settings.json");
    }

    public BreakSettings Load()
    {
        try
        {
            if (!File.Exists(_settingsFilePath))
                return new BreakSettings();

            string json = File.ReadAllText(_settingsFilePath);

            BreakSettings? settings =
                JsonSerializer.Deserialize<BreakSettings>(
                    json, JsonOptions);

            if (settings == null || !Validate(settings))
            {
                Debug.WriteLine("Invalid settings file.");
                return new BreakSettings();
            }

            return settings;
        }
        catch (Exception ex) when (
            ex is IOException ||
            ex is UnauthorizedAccessException ||
            ex is JsonException)
        {
            Debug.WriteLine(
                $"Failed to load settings: {ex.Message}");

            return new BreakSettings();
        }
    }

    public void Save(BreakSettings settings)
    {
        if (!Validate(settings))
        {
            throw new ArgumentException(
                "Invalid break settings.",
                nameof(settings));
        }

        Directory.CreateDirectory(_settingsDirectory);

        string json = JsonSerializer.Serialize(
            settings, JsonOptions);

        string tempFilePath = Path.Combine(
            _settingsDirectory,
            $"{Guid.NewGuid():N}.tmp");

        try
        {
            File.WriteAllText(tempFilePath, json);

            File.Move(
                tempFilePath,
                _settingsFilePath,
                overwrite: true);
        }
        finally
        {
            if (File.Exists(tempFilePath))
                File.Delete(tempFilePath);
        }
    }

    private static bool Validate(BreakSettings settings)
    {
        return
            settings.ShortBreakIntervalMinutes > 0 &&
            settings.ShortBreakDurationSeconds > 0 &&
            settings.LongBreakIntervalMinutes > 0 &&
            settings.LongBreakDurationMinutes > 0 &&

            settings.ShortBreakDurationSeconds <
                settings.ShortBreakIntervalMinutes * 60L &&

            settings.LongBreakDurationMinutes <
                settings.LongBreakIntervalMinutes;
    }
}