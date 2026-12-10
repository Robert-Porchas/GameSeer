using System.Text;
using System.Text.Json;
using Trainer.Core.Models;
using Trainer.Core.Settings;

namespace Trainer.Core.Tests;

public sealed class PreferencesStoreTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("gameseer-settings-").FullName;
    private string SettingsPath => Path.Combine(_directory, "settings.json");
    private PreferencesStore Store => new(SettingsPath);

    [Fact]
    public void MissingSettingsUseDefaultsWithoutAnError()
    {
        var result = new PreferencesStore(Path.Combine(_directory, "missing", "settings.json")).Load();

        Assert.Null(result.Error);
        Assert.True(result.Settings.GameHotkeysEnabled);
        Assert.True(result.Settings.SoundsEnabled);
        Assert.True(result.Settings.NotificationsEnabled);
        Assert.False(result.Settings.MinimizeToTray);
        Assert.True(Path.IsPathFullyQualified(result.Settings.ProfileDirectory));
        Assert.Equal("Ctrl+Shift+F11", result.Settings.EmergencyHotkey);
        Assert.Empty(result.Settings.Hotkeys);
    }

    [Fact]
    public void RoundTripsPreferencesAndDisabledBindings()
    {
        var directory = Path.Combine(_directory, "profile library");
        var settings = new TrainerPreferences
        {
            GameHotkeysEnabled = false,
            SoundsEnabled = false,
            NotificationsEnabled = false,
            MinimizeToTray = true,
            ProfileDirectory = directory,
            EmergencyHotkey = " shift + ctrl + F9 ",
            Hotkeys = new()
            {
                ["fixture-gold/set-gold"] = "ctrl+f3",
                ["fixture-second/set-gold"] = "Ctrl+F3",
                ["fixture-gold/freeze-health"] = null
            }
        };

        Store.Save(settings);
        var result = Store.Load();

        Assert.Null(result.Error);
        Assert.Equal(1, result.Settings.SchemaVersion);
        Assert.False(result.Settings.GameHotkeysEnabled);
        Assert.False(result.Settings.SoundsEnabled);
        Assert.False(result.Settings.NotificationsEnabled);
        Assert.True(result.Settings.MinimizeToTray);
        Assert.Equal(directory, result.Settings.ProfileDirectory);
        Assert.Equal("Ctrl+Shift+F9", result.Settings.EmergencyHotkey);
        Assert.Equal("Ctrl+F3", result.Settings.Hotkeys["fixture-gold/set-gold"]);
        Assert.Equal("Ctrl+F3", result.Settings.Hotkeys["fixture-second/set-gold"]);
        Assert.Null(result.Settings.Hotkeys["fixture-gold/freeze-health"]);
        Assert.Equal("ctrl+f3", settings.Hotkeys["fixture-gold/set-gold"]);
    }

    [Theory]
    [InlineData("{", "JSON")]
    [InlineData("{}", "schemaVersion")]
    [InlineData("{\"schemaVersion\":2}", "Unsupported settings schema version 2")]
    [InlineData("{\"schemaVersion\":1,\"schemaVersion\":1}", "duplicate")]
    [InlineData("{\"schemaVersion\":1,\"hotkeys\":{\"fixture/gold\":\"F1\",\"fixture/gold\":\"F2\"}}", "duplicate")]
    [InlineData("{\"schemaVersion\":1,\"typo\":true}", "typo")]
    [InlineData("{\"schemaVersion\":1,\"minimizeToTray\":\"yes\"}", "minimizeToTray")]
    [InlineData("{\"schemaVersion\":1,\"profileDirectory\":\"relative\"}", "absolute path")]
    [InlineData("{\"schemaVersion\":1,\"profileDirectory\":null}", "ProfileDirectory")]
    [InlineData("{\"schemaVersion\":1,\"hotkeys\":{\"../gold\":\"F1\"}}", "override ID")]
    [InlineData("{\"schemaVersion\":1,\"hotkeys\":{\"fixture/gold\":\"F12\"}}", "reserves F12")]
    [InlineData("{\"schemaVersion\":1,\"hotkeys\":{\"fixture/gold\":\"shift+ctrl+F11\"}}", "Disable all")]
    [InlineData("{\"schemaVersion\":1,\"hotkeys\":{\"fixture/gold\":\"F1\",\"fixture/health\":\"f1\"}}", "duplicates F1")]
    public void InvalidFilesUseDefaultsAndRetainTheOriginal(string json, string message)
    {
        File.WriteAllText(SettingsPath, json);

        var result = Store.Load();

        Assert.Contains(message, result.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Defaults are active", result.Error);
        Assert.Empty(result.Settings.Hotkeys);
        Assert.Equal("Ctrl+Shift+F11", result.Settings.EmergencyHotkey);
        Assert.Equal(json, File.ReadAllText(SettingsPath));
    }

    [Fact]
    public void RejectsOversizedSettings()
    {
        File.WriteAllText(SettingsPath, new string(' ', 256 * 1024 + 1));

        Assert.Contains("256 KiB", Store.Load().Error);
    }

    [Fact]
    public void RejectsMalformedUtf8InProfileDirectory()
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new
        {
            schemaVersion = 1,
            profileDirectory = Path.Combine(_directory, "invalid")
        });
        bytes[bytes.AsSpan().IndexOf("invalid"u8)] = 0xFF;
        File.WriteAllBytes(SettingsPath, bytes);

        Assert.Contains("Defaults are active", Store.Load().Error);
    }

    [Fact]
    public void ReadsUtf8WithByteOrderMark()
    {
        File.WriteAllText(SettingsPath, """{"schemaVersion":1,"minimizeToTray":true}""", Encoding.UTF8);

        var result = Store.Load();

        Assert.Null(result.Error);
        Assert.True(result.Settings.MinimizeToTray);
    }

    [Fact]
    public void InvalidEditLeavesPriorSettingsAndValidEditReplacesThem()
    {
        var original = new TrainerPreferences { ProfileDirectory = _directory };
        Store.Save(original);
        var initial = File.ReadAllText(SettingsPath);

        Assert.Throws<TrainerException>(() => Store.Save(original with { EmergencyHotkey = "F12" }));
        Assert.Equal(initial, File.ReadAllText(SettingsPath));

        Store.Save(original with { MinimizeToTray = true });
        var current = Store.Load();
        Assert.Null(current.Error);
        Assert.True(current.Settings.MinimizeToTray);
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public void FailedReplacementCleansUpItsTemporaryFile()
    {
        Directory.CreateDirectory(SettingsPath);

        var error = Assert.Throws<TrainerException>(() => Store.Save(new() { ProfileDirectory = _directory }));

        Assert.Contains("Could not save settings", error.Message);
        Assert.True(Directory.Exists(SettingsPath));
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
