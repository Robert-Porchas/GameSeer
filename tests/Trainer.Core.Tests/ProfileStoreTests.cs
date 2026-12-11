using System.Text;
using Trainer.Core.Cheats;
using Trainer.Core.Models;
using Trainer.Core.Profiles;

namespace Trainer.Core.Tests;

public sealed class ProfileStoreTests : IDisposable
{
    private const string ModuleProfile = """
        {
          "schemaVersion": 1,
          "id": "sample",
          "name": "Sample",
          "description": "Profile validation fixture",
          "executableName": "Sample.exe",
          "compatibility": {
            "fileVersions": ["1.0.0.0"],
            "layoutGuard": {
              "address": { "module": "Sample.exe", "rootOffset": 32, "offsets": [] },
              "expected": 18446744073709551615
            }
          },
          "cheats": [{
            "id": "money",
            "name": "Money",
            "description": "Set the value",
            "kind": "set",
            "valueType": "uint64",
            "value": "18446744073709551615",
            "address": { "module": "Sample.exe", "rootOffset": 64, "offsets": [-8, 0] },
            "hotkey": "Ctrl+Shift+F1"
          }]
        }
        """;

    private const string FixtureProfile = """
        {
          "schemaVersion": 1,
          "id": "owned-fixture",
          "name": "Test Target",
          "description": "Owned fixture",
          "executableName": "Trainer.TestTarget.exe",
          "compatibility": { "fileVersions": ["1.0.0.0"] },
          "cheats": [{
            "id": "health",
            "name": "Health",
            "description": "Freeze the value",
            "kind": "freeze",
            "valueType": "int32",
            "value": "200",
            "address": { "provider": "fixture", "offsets": [8] },
            "freezeIntervalMs": 50
          }]
        }
        """;

    private readonly string _directory = Directory.CreateTempSubdirectory("gameseer-profiles-").FullName;
    private string BuiltInDirectory => Path.Combine(_directory, "builtin");
    private string UserDirectory => Path.Combine(_directory, "user");
    private ProfileStore Store => new(BuiltInDirectory, UserDirectory);

    [Fact]
    public void ReadsSchemaConformantModuleProfileWithFullNumericRange()
    {
        var profile = ProfileStore.Read(Write(_directory, "input.json", ModuleProfile));

        Assert.Equal(1, profile.SchemaVersion);
        Assert.Equal("sample", profile.Id);
        Assert.Equal(ulong.MaxValue, Assert.IsType<LayoutGuard>(profile.Compatibility.LayoutGuard).Expected);
        var cheat = Assert.Single(profile.Cheats);
        Assert.Equal(MemoryValueType.UInt64, cheat.ValueType);
        Assert.Equal("18446744073709551615", cheat.Value);
        Assert.Equal([-8L, 0L], cheat.Address.Offsets);
        Assert.Equal("Ctrl+Shift+F1", cheat.Hotkey);
        Assert.Null(cheat.Verified);
    }

    [Theory]
    [InlineData("\"schemaVersion\": 1", "\"schemaVersion\": 2", "Unsupported profile schema version 2")]
    [InlineData("\"name\": \"Sample\"", "\"name\": \"Sample\", \"name\": \"Overwrite\"", "duplicate")]
    [InlineData("\"name\": \"Sample\"", "\"script\": \"Oops\", \"name\": \"Sample\"", "schema v1")]
    [InlineData("\"name\": \"Sample\"", "\"artwork\": \"../sample.png\", \"name\": \"Sample\"", "artwork")]
    [InlineData("\"id\": \"sample\"", "\"id\": \"sample\\n\"", "schema v1")]
    [InlineData("\"executableName\": \"Sample.exe\"", "\"executableName\": \"C:\\\\Sample.exe\"", "executableName")]
    [InlineData("\"rootOffset\": 64", "\"rootOffset\": -1", "rootOffset")]
    [InlineData("\"rootOffset\": 64", "\"rootOffset\": 1e9999", "rootOffset")]
    [InlineData("\"rootOffset\": 64", "\"rootOffset\": 9223372036854775808", "rootOffset")]
    [InlineData("\"expected\": 18446744073709551615", "\"expected\": 18446744073709551616", "expected")]
    [InlineData("\"valueType\": \"uint64\"", "\"valueType\": \"UInt64\"", "valueType")]
    [InlineData("\"value\": \"18446744073709551615\"", "\"value\": 1", "value")]
    [InlineData("\"value\": \"18446744073709551615\"", "\"value\": \"-1\"", "numeric range")]
    [InlineData("\"hotkey\": \"Ctrl+Shift+F1\"", "\"hotkey\": \"Ctrl+Shift+F1\", \"verified\": \"true\"", "verified")]
    [InlineData("\"name\": \"Sample\"", "\"name\": \"\\uD800\"", "invalid profile JSON")]
    [InlineData("\"hotkey\": \"Ctrl+Shift+F1\"", "\"hotkey\": \"F12\"", "F12")]
    [InlineData("\"hotkey\": \"Ctrl+Shift+F1\"", "\"hotkey\": \"Ctrl+Shift+F1\", \"freezeIntervalMs\": 50", "schema v1")]
    public void RejectsInvalidProfile(string original, string replacement, string message)
    {
        var path = Write(_directory, "broken.json", ModuleProfile.Replace(original, replacement, StringComparison.Ordinal));

        var error = Assert.Throws<TrainerException>(() => ProfileStore.Read(path));

        Assert.Contains(message, error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RequiresModuleLayoutGuard()
    {
        var path = Write(_directory, "broken.json", ModuleProfile.Replace(
            """
            "fileVersions": ["1.0.0.0"],
                "layoutGuard": {
                  "address": { "module": "Sample.exe", "rootOffset": 32, "offsets": [] },
                  "expected": 18446744073709551615
                }
            """,
            "\"fileVersions\": [\"1.0.0.0\"]",
            StringComparison.Ordinal));

        var error = Assert.Throws<TrainerException>(() => ProfileStore.Read(path));

        Assert.Contains("layout guard", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RejectsFixtureProviderAsExplicitLayoutGuard()
    {
        var path = Write(_directory, "invalid-guard.json", FixtureProfile.Replace(
            """
            "compatibility": { "fileVersions": ["1.0.0.0"] }
            """,
            """
            "compatibility": {
              "fileVersions": ["1.0.0.0"],
              "layoutGuard": {
                "address": { "provider": "fixture", "offsets": [0] },
                "expected": 0
              }
            }
            """,
            StringComparison.Ordinal));

        var error = Assert.Throws<TrainerException>(() => ProfileStore.Read(path));
        Assert.Contains("layoutGuard", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AcceptsFixtureProviderOnlyForTheFixtureExecutable()
    {
        var target = Write(_directory, "fixture.json", FixtureProfile);
        var profile = ProfileStore.Read(target);
        var cheat = Assert.Single(profile.Cheats);
        Assert.Equal("fixture", cheat.Address.Provider);
        Assert.Equal(50, cheat.FreezeIntervalMs);

        var path = Write(_directory, "wrong-exe.json",
            FixtureProfile.Replace("Trainer.TestTarget.exe", "Sample.exe", StringComparison.Ordinal));
        var error = Assert.Throws<TrainerException>(() => ProfileStore.Read(path));
        Assert.Contains("reserved for Trainer.TestTarget.exe", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("money", "Alt+F4", "Cheat ID")]
    [InlineData("another-cheat", "shift+ctrl+f1", "conflicts")]
    public void RejectsDuplicateCheatIdsAndEquivalentHotkeys(string id, string hotkey, string message)
    {
        var secondCheat = $$"""
            ,{
              "id": "{{id}}",
              "name": "Another",
              "description": "Another action",
              "kind": "set",
              "valueType": "int32",
              "value": "1",
              "address": { "module": "Sample.exe", "rootOffset": 128, "offsets": [] },
              "hotkey": "{{hotkey}}"
            }
            """;
        var insertAt = ModuleProfile.LastIndexOf(']');
        var path = Write(_directory, "duplicate.json", ModuleProfile.Insert(insertAt, secondCheat));

        var error = Assert.Throws<TrainerException>(() => ProfileStore.Read(path));

        Assert.Contains(message, error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LoadsOtherProfilesWhenOneFailsAndPreservesBuiltInId()
    {
        var builtInPath = Write(BuiltInDirectory, "sample.json", ModuleProfile);
        var duplicate = Write(UserDirectory, "other-name.json", ModuleProfile);
        var invalid = Write(UserDirectory, "broken.json", "{");
        Write(UserDirectory, "owned-fixture.JSON", FixtureProfile);

        var library = Store.Load();

        Assert.Equal(2, library.Profiles.Count);
        Assert.Contains(library.Profiles, entry => entry.SourcePath == builtInPath);
        Assert.Contains(library.Errors, error => error.Path == duplicate && error.Message.Contains("already used"));
        Assert.Contains(library.Errors, error => error.Path == invalid && error.Message.Contains("Invalid profile JSON"));
    }

    [Fact]
    public void ImportsAndExportsWithoutOverwritingExistingProfilesOnFailure()
    {
        var input = Write(_directory, "input.json", FixtureProfile);
        var library = Store;

        var imported = library.Import(input);

        Assert.StartsWith(UserDirectory, imported.SourcePath, StringComparison.Ordinal);
        Assert.Equal(imported.SourcePath, Assert.Single(library.Load().Profiles).SourcePath);
        var duplicate = Assert.Throws<TrainerException>(() => library.Import(input));
        Assert.Contains("already in the library", duplicate.Message, StringComparison.Ordinal);

        var output = Path.Combine(_directory, "export.json");
        library.Export(imported.Profile, output);
        var content = File.ReadAllText(output);
        Assert.Contains("\"valueType\": \"int32\"", content, StringComparison.Ordinal);
        Assert.Equal(imported.Profile.Id, ProfileStore.Read(output).Id);
        Assert.Throws<TrainerException>(() => library.Export(imported.Profile with { SchemaVersion = 2 }, output));
        Assert.Equal(content, File.ReadAllText(output));
        Assert.Empty(Directory.GetFiles(UserDirectory, "*.tmp"));
    }

    [Fact]
    public void CreatesValidUserProfilesAndPreservesVerificationStatusThroughUpdatesAndExport()
    {
        var sample = ProfileStore.Read(Write(_directory, "input.json", ModuleProfile));
        var cheat = Assert.Single(sample.Cheats);
        var draft = sample with { Cheats = [cheat with { Verified = false }] };
        var store = Store;

        ProfileStore.Validate(draft);
        Assert.Throws<TrainerException>(() => ProfileStore.Validate(draft with { Cheats = [] }));
        var created = store.Create(draft);
        Assert.Equal(Path.Combine(UserDirectory, "profile-sample.json"), created.SourcePath);
        Assert.True(store.IsEditable(created));
        Assert.False(Assert.Single(ProfileStore.Read(created.SourcePath).Cheats).Verified);
        Assert.Throws<TrainerException>(() => store.Create(draft));

        var updated = store.Update(created, draft with { Cheats = [cheat with { Verified = true }] });
        Assert.Equal(created.SourcePath, updated.SourcePath);
        var output = Path.Combine(_directory, "export.json");
        store.Export(updated.Profile, output);
        Assert.True(Assert.Single(ProfileStore.Read(updated.SourcePath).Cheats).Verified);
        Assert.True(Assert.Single(ProfileStore.Read(output).Cheats).Verified);
        Assert.Empty(Directory.GetFiles(UserDirectory, "*.tmp"));
    }

    [Fact]
    public void UpdatePreservesTheIdAndAllowsFormattingOnlyDifferencesOnDisk()
    {
        var path = Write(UserDirectory, "observed.json", ModuleProfile);
        var store = Store;
        var original = Assert.Single(store.Load().Profiles);

        File.WriteAllText(path, "\n" + ModuleProfile + "\n");
        Assert.Throws<TrainerException>(() => store.Update(original, original.Profile with { Id = "new-id" }));
        Assert.Throws<TrainerException>(() => store.Update(original, original.Profile with { Cheats = [] }));
        Assert.Equal("Sample", ProfileStore.Read(path).Name);

        var updated = store.Update(original, original.Profile with { Name = "Updated" });
        Assert.Equal(path, updated.SourcePath);
        Assert.Equal(original.Profile.Id, ProfileStore.Read(path).Id);
        Assert.Equal("Updated", ProfileStore.Read(path).Name);
    }

    [Fact]
    public void RejectsAStaleUpdateWithoutOverwritingTheNewerProfile()
    {
        var path = Write(UserDirectory, "observed.json", ModuleProfile);
        var original = Assert.Single(Store.Load().Profiles);
        File.WriteAllText(path, ModuleProfile.Replace("\"Sample\"", "\"Newer from disk\"", StringComparison.Ordinal));

        var error = Assert.Throws<TrainerException>(() => Store.Update(original, original.Profile with { Name = "Stale" }));

        Assert.Contains("Reload", error.Message, StringComparison.Ordinal);
        Assert.Equal("Newer from disk", ProfileStore.Read(path).Name);
    }

    [Fact]
    public async Task ConcurrentUpdatesFromTheSameSnapshotSaveOnlyOnce()
    {
        Write(UserDirectory, "observed.json", ModuleProfile);
        var original = Assert.Single(Store.Load().Profiles);

        var results = await Task.WhenAll(Task.Run(() => Save("First")), Task.Run(() => Save("Second")));

        var saved = Assert.Single(results.OfType<LoadedProfile>());
        Assert.Equal(saved.Profile.Name, ProfileStore.Read(original.SourcePath).Name);

        LoadedProfile? Save(string name)
        {
            try
            {
                return Store.Update(original, original.Profile with { Name = name });
            }
            catch (TrainerException error)
            {
                Assert.Contains("Reload", error.Message, StringComparison.Ordinal);
                return null;
            }
        }
    }

    [Fact]
    public void RejectsEditingBuiltInAndOutsideProfilesEvenWhenDirectoriesCoincide()
    {
        var path = Write(BuiltInDirectory, "sample.json", ModuleProfile);
        var profile = ProfileStore.Read(path);
        var bundled = new LoadedProfile(profile, path);
        var store = Store;
        var sharedDirectoryStore = new ProfileStore(BuiltInDirectory, Path.Combine(BuiltInDirectory, "."));
        var outsideFile = Write(Path.Combine(UserDirectory, "..", "outside"), "sample.json", ModuleProfile);
        var outside = new LoadedProfile(profile, outsideFile);

        Assert.False(store.IsEditable(outside));
        Assert.False(store.IsEditable(bundled));
        Assert.False(sharedDirectoryStore.IsEditable(bundled));
        Assert.Throws<TrainerException>(() => store.Update(outside, profile with { Name = "Outside" }));
        Assert.Throws<TrainerException>(() => sharedDirectoryStore.Update(bundled, profile with { Name = "Bundled" }));
        Assert.Throws<TrainerException>(() => sharedDirectoryStore.Create(profile with { Id = "new" }));
        Assert.Equal("Sample", ProfileStore.Read(path).Name);
        Assert.Equal("Sample", ProfileStore.Read(outsideFile).Name);
    }

    [Fact]
    public void RejectsLargeFilesBeforeParsingThem()
    {
        var path = Write(_directory, "large.json", new string(' ', 256 * 1024 + 1));

        var error = Assert.Throws<TrainerException>(() => ProfileStore.Read(path));

        Assert.Contains("256 KiB", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadsUtf8WithByteOrderMark()
    {
        var path = Path.Combine(_directory, "with-bom.json");
        File.WriteAllText(path, FixtureProfile, Encoding.UTF8);

        Assert.Equal("owned-fixture", ProfileStore.Read(path).Id);
    }

    [Fact]
    public void RejectsInvalidUtf8AsAProfileError()
    {
        var path = Path.Combine(_directory, "invalid-utf8.json");
        var bytes = Encoding.UTF8.GetBytes(FixtureProfile);
        bytes[bytes.AsSpan().IndexOf("Test Target"u8)] = 0xff;
        File.WriteAllBytes(path, bytes);

        Assert.Throws<TrainerException>(() => ProfileStore.Read(path));
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static string Write(string directory, string name, string content)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, name);
        File.WriteAllText(path, content);
        return path;
    }
}
