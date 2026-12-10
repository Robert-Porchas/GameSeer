using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Trainer.Core.Hotkeys;
using Trainer.Core.Models;

namespace Trainer.Core.Settings;

public sealed record PreferenceLoadResult(TrainerPreferences Settings, string? Error);

public sealed class PreferencesStore(string path)
{
    private const int MaximumBytes = 256 * 1024;
    private const int MaximumIdentifierLength = 64;
    private const int MaximumShortcutLength = 64;

    private static readonly Regex OverrideId = new(@"\A[a-z0-9]+(?:-[a-z0-9]+)*/[a-z0-9]+(?:-[a-z0-9]+)*\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        MaxDepth = 8,
        WriteIndented = true
    };

    private readonly string _path = Path.GetFullPath(path);

    public PreferenceLoadResult Load()
    {
        try
        {
            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            var length = stream.Length;
            if (length > MaximumBytes)
                throw new TrainerException($"Settings must fit within {MaximumBytes / 1024} KiB.");

            var bytes = new byte[(int)length];
            stream.ReadExactly(bytes);
            if (stream.ReadByte() != -1)
                throw new TrainerException("The settings file changed while it was being read.");

            var json = bytes.AsSpan();
            if (json.StartsWith(Encoding.UTF8.Preamble))
                json = json[Encoding.UTF8.Preamble.Length..];

            var settings = JsonSerializer.Deserialize<TrainerPreferences>(json, Json)
                ?? throw new TrainerException("The settings file must contain a JSON object.");
            return new(Normalize(settings), null);
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(new(), null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or
            JsonException or InvalidOperationException or TrainerException)
        {
            return new(new(), $"Could not load settings from '{_path}'. {error.Message} Defaults are active.");
        }
    }

    public void Save(TrainerPreferences settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var validated = Normalize(settings);

        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(validated, Json);
            if (bytes.Length > MaximumBytes)
                throw new TrainerException($"Settings must fit within {MaximumBytes / 1024} KiB.");

            var directory = Path.GetDirectoryName(_path)
                ?? throw new IOException("Choose a settings file with a parent directory.");
            Directory.CreateDirectory(directory);
            var temporary = Path.Combine(directory, $".settings-{Guid.NewGuid():N}.tmp");
            var created = false;
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    stream.Write(bytes);
                    stream.Flush(flushToDisk: true);
                }

                File.Move(temporary, _path, overwrite: true);
                created = false;
            }
            finally
            {
                if (created)
                    File.Delete(temporary);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new TrainerException($"Could not save settings to '{_path}'. {error.Message}", error);
        }
    }

    private static TrainerPreferences Normalize(TrainerPreferences settings)
    {
        if (settings.SchemaVersion != TrainerPreferences.CurrentSchemaVersion)
            throw new TrainerException($"Unsupported settings schema version {settings.SchemaVersion}. " +
                $"Use version {TrainerPreferences.CurrentSchemaVersion}.");

        var directory = NormalizeDirectory(settings.ProfileDirectory);
        var emergency = ParseHotkey(settings.EmergencyHotkey, "Disable all shortcut");
        if (settings.Hotkeys is null)
            throw new TrainerException("Hotkey overrides must be a map of profile and cheat IDs.");

        var overrides = new Dictionary<string, string?>(StringComparer.Ordinal);
        var chords = new HashSet<(string ProfileId, HotkeyChord Chord)>();
        foreach (var (id, binding) in settings.Hotkeys)
        {
            var separator = id.IndexOf('/');
            if (separator is < 1 or > MaximumIdentifierLength ||
                id.Length - separator - 1 is < 1 or > MaximumIdentifierLength || !OverrideId.IsMatch(id))
                throw new TrainerException("Invalid hotkey override ID. Use 'profile-id/cheat-id'.");

            if (binding is null)
            {
                overrides.Add(id, null);
                continue;
            }

            var chord = ParseHotkey(binding, $"Shortcut for '{id}'");
            if (chord == emergency)
                throw new TrainerException($"Shortcut for '{id}' conflicts with Disable all ({emergency}).");
            if (!chords.Add((id[..separator], chord)))
                throw new TrainerException($"Shortcut for '{id}' duplicates {chord} in the same profile.");

            overrides.Add(id, chord.ToString());
        }

        return settings with { ProfileDirectory = directory, EmergencyHotkey = emergency.ToString(), Hotkeys = overrides };
    }

    private static string NormalizeDirectory(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Path.IsPathFullyQualified(value))
            throw new TrainerException("Enter an absolute path for the user profile folder.");

        try
        {
            return Path.GetFullPath(value);
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new TrainerException($"The user profile folder path is invalid. {error.Message}", error);
        }
    }

    private static HotkeyChord ParseHotkey(string? binding, string label)
    {
        if (binding?.Length > MaximumShortcutLength)
            throw new TrainerException($"{label} must be at most {MaximumShortcutLength} characters.");

        try
        {
            return HotkeyChord.Parse(binding ?? "");
        }
        catch (TrainerException error)
        {
            throw new TrainerException($"{label} is invalid. {error.Message}", error);
        }
    }
}
