using System.Text.Json.Serialization;

namespace Trainer.Core.Settings;

public sealed record TrainerPreferences
{
    internal const int CurrentSchemaVersion = 1;

    [JsonRequired]
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public bool GameHotkeysEnabled { get; init; } = true;
    public bool SoundsEnabled { get; init; } = true;
    public bool NotificationsEnabled { get; init; } = true;
    public bool MinimizeToTray { get; init; }
    public string ProfileDirectory { get; init; } = Path.Combine(LocalDirectory, "profiles");
    public string EmergencyHotkey { get; init; } = "Ctrl+Shift+F11";
    public Dictionary<string, string?> Hotkeys { get; init; } = new(StringComparer.Ordinal);

    public static string LocalDirectory => Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "GameSeer");
}
