using System.IO;
using Microsoft.Win32;
using Trainer.Core.Hotkeys;
using Trainer.Core.Models;
using Trainer.Core.Profiles;

namespace Trainer.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private bool _gameHotkeysEnabled;
    private bool _soundsEnabled;
    private bool _notificationsEnabled;
    private bool _minimizeToTray;
    private string _profileDirectory = "";
    private string _emergencyHotkey = "";

    public bool GameHotkeysEnabled { get => _gameHotkeysEnabled; set => Set(ref _gameHotkeysEnabled, value); }
    public bool SoundsEnabled { get => _soundsEnabled; set => Set(ref _soundsEnabled, value); }
    public bool NotificationsEnabled { get => _notificationsEnabled; set => Set(ref _notificationsEnabled, value); }
    public bool MinimizeToTray { get => _minimizeToTray; set => Set(ref _minimizeToTray, value); }
    public string ProfileDirectory { get => _profileDirectory; set => Set(ref _profileDirectory, value); }
    public string EmergencyHotkey { get => _emergencyHotkey; set => Set(ref _emergencyHotkey, value); }

    private void CopyPreferencesToForm()
    {
        GameHotkeysEnabled = _preferences.GameHotkeysEnabled;
        SoundsEnabled = _preferences.SoundsEnabled;
        NotificationsEnabled = _preferences.NotificationsEnabled;
        MinimizeToTray = _preferences.MinimizeToTray;
        ProfileDirectory = _preferences.ProfileDirectory;
        EmergencyHotkey = _preferences.EmergencyHotkey;
    }

    private Task ChooseProfileDirectoryAsync()
    {
        var dialog = new OpenFolderDialog { Title = "Choose the user profile folder" };
        if (dialog.ShowDialog() == true)
            ProfileDirectory = dialog.FolderName;

        return Task.CompletedTask;
    }

    private async Task SaveSettingsAsync()
    {
        if (!Path.IsPathFullyQualified(ProfileDirectory))
            throw new TrainerException("Enter an absolute path for the user profile folder.");

        var directory = Path.GetFullPath(ProfileDirectory);
        var directoryChanged = !string.Equals(directory, _preferences.ProfileDirectory, StringComparison.OrdinalIgnoreCase);
        if (_game is not null && directoryChanged)
            throw new TrainerException("Detach before changing the profile folder.");

        if (directoryChanged)
            await Task.Run(() => Directory.CreateDirectory(directory));

        var emergency = HotkeyChord.Parse(EmergencyHotkey);
        var previousEmergency = HotkeyChord.Parse(_preferences.EmergencyHotkey);
        var replacement = _preferences with
        {
            GameHotkeysEnabled = GameHotkeysEnabled,
            SoundsEnabled = SoundsEnabled,
            NotificationsEnabled = NotificationsEnabled,
            MinimizeToTray = MinimizeToTray,
            ProfileDirectory = directory,
            EmergencyHotkey = emergency.ToString()
        };
        _hotkeys.SetEmergency(emergency, RequestDisableAll);
        try
        {
            await Task.Run(() => _settings.Save(replacement));
        }
        catch
        {
            TryRestoreHotkey(() => _hotkeys.SetEmergency(previousEmergency, RequestDisableAll));
            throw;
        }

        _preferences = replacement;
        CopyPreferencesToForm();
        if (directoryChanged)
            await LoadLibraryAsync();
        if (_game is not null)
            RegisterGameHotkeys();

        Feedback = "Settings updated.";
    }

    private static string HotkeyId(GameProfile profile, CheatProfile cheat) => $"{profile.Id}/{cheat.Id}";

    private string? EffectiveHotkey(GameProfile game, CheatProfile cheat) =>
        _preferences.Hotkeys.TryGetValue(HotkeyId(game, cheat), out var binding) ? binding : cheat.Hotkey;

    public Task SaveHotkeyAsync(CheatRow row) => RunBusyAsync(() => SaveCheatBindingAsync(row));

    private async Task SaveCheatBindingAsync(CheatRow row)
    {
        if (SelectedProfile is not { Profile: var game } || !Cheats.Contains(row))
            return;

        HotkeyChord? chord = string.IsNullOrWhiteSpace(row.HotkeyText) ? null : HotkeyChord.Parse(row.HotkeyText);
        if (chord is not null)
        {
            if (chord == HotkeyChord.Parse(_preferences.EmergencyHotkey))
                throw new TrainerException("This shortcut is assigned to Disable all.");

            foreach (var other in game.Cheats.Where(cheat => cheat.Id != row.Profile.Id))
            {
                if (EffectiveHotkey(game, other) is { } assigned && HotkeyChord.Parse(assigned) == chord)
                    throw new TrainerException($"This shortcut is assigned to {other.Name}.");
            }
        }

        var previous = EffectiveHotkey(game, row.Profile);
        HotkeyChord? previousChord = previous is null ? null : HotkeyChord.Parse(previous);
        var replacement = _preferences with
        {
            Hotkeys = new(_preferences.Hotkeys, StringComparer.Ordinal)
            {
                [HotkeyId(game, row.Profile)] = chord?.ToString()
            }
        };

        ApplyLiveBinding(row, chord);
        try
        {
            await Task.Run(() => _settings.Save(replacement));
        }
        catch
        {
            TryRestoreHotkey(() => ApplyLiveBinding(row, previousChord));
            throw;
        }

        _preferences = replacement;
        row.HotkeyText = chord?.ToString() ?? "";
        row.SetHotkeyError(null);
        Feedback = chord is null ? $"Cleared the shortcut for {row.Name}." : $"Assigned {chord} to {row.Name}.";
    }

    private void ApplyLiveBinding(CheatRow row, HotkeyChord? chord)
    {
        if (_game is { Session.IsActive: true } session && _preferences.GameHotkeysEnabled)
            _hotkeys.SetCheat(row.Profile.Id, chord, session.Session.Process.Id, () => row.ExecuteCommand.Execute(null));
    }

    private void TryRestoreHotkey(Action restore)
    {
        try
        {
            restore();
        }
        catch (TrainerException error)
        {
            _log.Write(new(Core.Abstractions.DiagnosticLevel.Warning, "hotkey.restore", error.Message));
        }
    }

    private void RegisterGameHotkeys()
    {
        _hotkeys.ClearGame();
        if (_game is not { Session.IsActive: true } session || SelectedProfile is not { Profile: var game })
            return;

        var conflicts = 0;
        foreach (var row in Cheats)
        {
            row.SetHotkeyError(null);
            if (!_preferences.GameHotkeysEnabled || EffectiveHotkey(game, row.Profile) is not { } binding)
                continue;

            try
            {
                _hotkeys.SetCheat(row.Profile.Id, HotkeyChord.Parse(binding), session.Session.Process.Id,
                    () => row.ExecuteCommand.Execute(null));
            }
            catch (TrainerException error)
            {
                conflicts++;
                row.SetHotkeyError(error.Message);
                _log.Write(new(Core.Abstractions.DiagnosticLevel.Warning, "hotkey.conflict", error.Message, session.Session.Process.Id));
            }
        }

        if (conflicts > 0)
            Feedback = $"{conflicts} shortcut(s) could not be registered. See the cheat list.";
    }
}
