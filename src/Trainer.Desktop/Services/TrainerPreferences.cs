using System.IO;

namespace Trainer.Desktop.Services;

internal sealed record TrainerPreferences
{
    public bool GameHotkeysEnabled { get; init; } = true;
    public bool SoundsEnabled { get; init; } = true;
    public bool NotificationsEnabled { get; init; } = true;
    public bool MinimizeToTray { get; init; }
    public string ProfileDirectory { get; init; } = Path.Combine(LocalDirectory, "profiles");
    public string EmergencyHotkey { get; init; } = "Ctrl+Shift+F11";
    public Dictionary<string, string?> Hotkeys { get; init; } = new(StringComparer.Ordinal);

    public static string LocalDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameSeer");
}
