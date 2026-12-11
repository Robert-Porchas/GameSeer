using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Json.Schema;
using Trainer.Core.Cheats;
using Trainer.Core.Hotkeys;
using Trainer.Core.Models;

namespace Trainer.Core.Profiles;

public sealed class ProfileStore(string builtInDirectory, string userDirectory)
{
    private const int CurrentVersion = 1;
    private const int MaxProfileBytes = 256 * 1024;
    private const int MaxJsonDepth = 24;
    private const string FixtureExecutable = "Trainer.TestTarget.exe";

    private static readonly StringComparer PathComparer = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private static readonly Lock UpdateGate = new();
    private static readonly Lazy<JsonSchema> Schema = new(LoadSchema);
    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        AllowDuplicateProperties = false,
        MaxDepth = MaxJsonDepth
    };

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
        MaxDepth = MaxJsonDepth,
        Converters =
        {
            new JsonStringEnumConverter<CheatKind>(new LowercaseNames(), allowIntegerValues: false),
            new JsonStringEnumConverter<MemoryValueType>(new LowercaseNames(), allowIntegerValues: false)
        }
    };

    private readonly string _builtInDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(builtInDirectory));
    private readonly string _userDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(userDirectory));

    public ProfileLibrary Load()
    {
        var profiles = new Dictionary<string, LoadedProfile>(StringComparer.Ordinal);
        var errors = new List<ProfileLoadError>();

        foreach (var directory in new[] { _builtInDirectory, _userDirectory }.Distinct(PathComparer))
        {
            foreach (var path in GetProfilePaths(directory, errors))
            {
                try
                {
                    var profile = Read(path);
                    if (!profiles.TryAdd(profile.Id, new(profile, path)))
                    {
                        var priorPath = profiles[profile.Id].SourcePath;
                        errors.Add(new(path, $"Profile ID '{profile.Id}' is already used by '{priorPath}'."));
                    }
                }
                catch (TrainerException error)
                {
                    errors.Add(new(path, error.Message));
                }
            }
        }

        return new(profiles.Values.ToArray(), errors.AsReadOnly());
    }

    public LoadedProfile Import(string inputPath) => Create(Read(inputPath));

    public LoadedProfile Create(GameProfile profile)
    {
        var bytes = Serialize(profile);
        var targetPath = Path.Combine(_userDirectory, $"profile-{profile.Id}.json");
        try
        {
            if (UserDirectoryIsBuiltIn())
                throw new TrainerException("Choose a user profile folder separate from the bundled profiles before saving.");

            if (File.Exists(targetPath) || Load().Profiles.Any(loaded => loaded.Profile.Id == profile.Id))
                throw new TrainerException($"Profile ID '{profile.Id}' is already in the library.");

            Directory.CreateDirectory(_userDirectory);
            WriteAtomically(targetPath, bytes, overwrite: false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new TrainerException($"Could not create profile '{profile.Id}'. {error.Message}", error);
        }

        return new(profile, targetPath);
    }

    public bool IsEditable(LoadedProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        try
        {
            var path = Path.GetFullPath(profile.SourcePath);
            return PathComparer.Equals(Path.GetDirectoryName(path), _userDirectory) &&
                string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase) &&
                !UserDirectoryIsBuiltIn() && new FileInfo(path).LinkTarget is null;
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public LoadedProfile Update(LoadedProfile original, GameProfile replacement)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(replacement);
        if (!string.Equals(original.Profile.Id, replacement.Id, StringComparison.Ordinal))
            throw new TrainerException("An existing profile ID cannot be changed. Create a new profile with the new ID.");

        var expected = Serialize(original.Profile);
        var bytes = Serialize(replacement);
        lock (UpdateGate)
        {
            if (!IsEditable(original))
                throw new TrainerException("Only regular profile files in the user profile folder can be edited. Create a copy with a new ID.");

            var path = Path.GetFullPath(original.SourcePath);
            try
            {
                var current = JsonSerializer.SerializeToUtf8Bytes(Read(path), SerializerOptions);
                if (!current.AsSpan().SequenceEqual(expected))
                    throw new TrainerException("This profile changed on disk. Reload it before saving your edits.");

                WriteAtomically(path, bytes, overwrite: true);
                return new(replacement, path);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                throw new TrainerException($"Could not update profile '{replacement.Id}'. {error.Message}", error);
            }
        }
    }

    public void Export(GameProfile game, string outputPath)
    {
        ArgumentNullException.ThrowIfNull(game);
        var bytes = Serialize(game);
        try
        {
            WriteAtomically(Path.GetFullPath(outputPath), bytes, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new TrainerException($"Could not export '{game.Id}'. {error.Message}", error);
        }
    }

    public static void Validate(GameProfile profile) => _ = Serialize(profile);

    public static GameProfile Read(string path)
    {
        try
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var length = stream.Length;
            if (length > MaxProfileBytes)
                throw new TrainerException($"Profiles must fit within {MaxProfileBytes / 1024} KiB.");

            var bytes = new byte[(int)length];
            stream.ReadExactly(bytes);
            if (stream.ReadByte() != -1)
                throw new TrainerException("The profile changed while being read.");

            return Parse(bytes);
        }
        catch (JsonException error)
        {
            throw new TrainerException($"Invalid profile JSON. {error.Message}", error);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new TrainerException($"Could not read the profile. {error.Message}", error);
        }
    }

    private static byte[] Serialize(GameProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(profile, SerializerOptions);
            if (bytes.Length > MaxProfileBytes)
                throw new TrainerException($"Profiles must fit within {MaxProfileBytes / 1024} KiB.");

            Parse(bytes);
            return bytes;
        }
        catch (JsonException error)
        {
            throw new TrainerException($"Could not serialize the profile. {error.Message}", error);
        }
    }

    private static GameProfile Parse(ReadOnlyMemory<byte> bytes)
    {
        if (bytes.Span.StartsWith(Encoding.UTF8.Preamble))
            bytes = bytes[Encoding.UTF8.Preamble.Length..];

        var schema = Schema.Value;
        try
        {
            using var document = JsonDocument.Parse(bytes, DocumentOptions);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("schemaVersion", out var versionElement) &&
                versionElement.ValueKind == JsonValueKind.Number &&
                versionElement.TryGetInt32(out var version) && version != CurrentVersion)
            {
                throw new TrainerException($"Unsupported profile schema version {version}. Use version {CurrentVersion}.");
            }

            ValidateSchema(schema, root);
            var profile = root.Deserialize<GameProfile>(SerializerOptions)
                ?? throw new TrainerException("The profile is empty.");
            ValidateSemantics(profile);
            return profile;
        }
        catch (InvalidOperationException error)
        {
            // JsonDocument can defer decoding malformed UTF-8 and escaped surrogates until evaluation.
            throw new TrainerException($"Invalid profile JSON. {error.Message}", error);
        }
    }

    private static JsonSchema LoadSchema()
    {
        using var stream = typeof(ProfileStore).Assembly.GetManifestResourceStream("GameSeer.GameProfileV1.json")
            ?? throw new InvalidOperationException("The game profile schema is missing.");
        using var document = JsonDocument.Parse(stream);
        return JsonSchema.Build(document.RootElement.Clone(), new BuildOptions { SchemaRegistry = new() });
    }

    private static void ValidateSchema(JsonSchema schema, JsonElement root)
    {
        var result = schema.Evaluate(root, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (result.IsValid)
            return;

        var details = result.Details ?? [];
        var errors = details.Append(result)
            .Where(detail => !detail.IsValid && detail.Errors is { Count: > 0 })
            // An unsuccessful predicate can be part of a successful conditional or negation.
            .Where(detail => !detail.EvaluationPath.ToString().Split('/').Any(segment => segment is "if" or "not"))
            .OrderByDescending(detail => detail.InstanceLocation.SegmentCount)
            .Select(detail => (Location: detail.InstanceLocation.ToString(), Errors: detail.Errors!))
            .SelectMany(detail => detail.Errors.Values.Select(message =>
                detail.Location.Length == 0 ? message : $"At {detail.Location}. {message}"))
            .Distinct(StringComparer.Ordinal)
            .Take(5);
        throw new TrainerException($"Profile does not match schema v{CurrentVersion}. {string.Join(" ", errors)}");
    }

    private static void ValidateSemantics(GameProfile profile)
    {
        var guard = profile.Compatibility.LayoutGuard;

        var checksums = profile.Compatibility.Sha256;
        if (checksums is not null && checksums.Distinct(StringComparer.OrdinalIgnoreCase).Count() != checksums.Count)
            throw new TrainerException("Compatibility contains duplicate SHA-256 fingerprints.");

        var cheatIds = new HashSet<string>(StringComparer.Ordinal);
        var hotkeys = new HashSet<HotkeyChord>();
        foreach (var cheat in profile.Cheats)
        {
            if (!cheatIds.Add(cheat.Id))
                throw new TrainerException($"Cheat ID '{cheat.Id}' is repeated.");

            ValidateProvider(cheat.Address, profile.ExecutableName);
            if (cheat.Address.Module is not null && guard?.Address.Module is null)
                throw new TrainerException($"Cheat '{cheat.Id}' requires a module-based compatibility layout guard.");

            ValidateCheatValueAndHotkey(cheat, hotkeys);
        }
    }

    private static void ValidateCheatValueAndHotkey(CheatProfile cheat, HashSet<HotkeyChord> hotkeys)
    {
        try
        {
            CheatValue.Parse(cheat.ValueType, cheat.Value);
            if (cheat.Hotkey is { } hotkey && !hotkeys.Add(HotkeyChord.Parse(hotkey)))
                throw new TrainerException($"Hotkey '{hotkey}' conflicts with another cheat.");
        }
        catch (TrainerException error)
        {
            throw new TrainerException($"Cheat '{cheat.Id}'. {error.Message}", error);
        }
    }

    private static void ValidateProvider(AddressProfile address, string executableName)
    {
        if (address.Provider is not null &&
            !string.Equals(executableName, FixtureExecutable, StringComparison.OrdinalIgnoreCase))
            throw new TrainerException($"The fixture address provider is reserved for {FixtureExecutable}.");
    }

    private bool UserDirectoryIsBuiltIn() => PathComparer.Equals(_builtInDirectory, _userDirectory) ||
        PathComparer.Equals(ResolveDirectory(new DirectoryInfo(_builtInDirectory)),
            ResolveDirectory(new DirectoryInfo(_userDirectory)));

    private static string ResolveDirectory(DirectoryInfo directory)
    {
        if (directory.Parent is not { } parent)
            return directory.FullName;

        if (directory.Exists && directory.ResolveLinkTarget(returnFinalTarget: true) is DirectoryInfo target)
            return ResolveDirectory(target);

        return Path.Combine(ResolveDirectory(parent), directory.Name);
    }

    private static string[] GetProfilePaths(string directory, List<ProfileLoadError> errors)
    {
        try
        {
            return Directory.GetFiles(directory, "*.json", new EnumerationOptions
            {
                IgnoreInaccessible = false,
                MatchCasing = MatchCasing.CaseInsensitive
            }).Order(StringComparer.Ordinal).ToArray();
        }
        catch (DirectoryNotFoundException)
        {
            return [];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            errors.Add(new(directory, $"Could not list profiles. {error.Message}"));
            return [];
        }
    }

    private static void WriteAtomically(string path, byte[] bytes, bool overwrite)
    {
        var directory = Path.GetDirectoryName(path)
            ?? throw new IOException("The profile path needs a parent directory.");
        var temporary = Path.Combine(directory, $".profile-{Guid.NewGuid():N}.tmp");
        var created = false;
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, path, overwrite);
            created = false;
        }
        finally
        {
            if (created)
                File.Delete(temporary);
        }
    }

    private sealed class LowercaseNames : JsonNamingPolicy
    {
        public override string ConvertName(string name) => name.ToLowerInvariant();
    }
}
