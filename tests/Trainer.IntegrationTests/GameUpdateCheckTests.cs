using System.Reflection;
using System.Security.Cryptography;
using Trainer.Core.Abstractions;
using Trainer.Core.Cheats;
using Trainer.Core.Models;
using Trainer.Core.Profiles;
using Trainer.Core.Sessions;
using Trainer.Games.Profiles;
using Trainer.Windows.Memory;
using Trainer.Windows.Processes;
using Trainer.Windows.Tests;

namespace Trainer.IntegrationTests;

public sealed class GameUpdateCheckTests
{
    private static readonly Assembly FixtureImage = typeof(GameUpdateCheckTests).Assembly;
    private static readonly ProcessCandidate Candidate = new(12, 34, FixtureImage.Location);
    private static readonly string FileVersion = FixtureImage.GetCustomAttribute<AssemblyFileVersionAttribute>()!.Version;
    private static readonly LayoutGuard Guard = new(new([], Candidate.ExecutableName, 16), 47);

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, null)]
    public async Task ReportsEachIdentityMatchAndReadsGuardedRowsRegardlessOfCompatibility(
        bool versionMatches, bool? fingerprintMatches)
    {
        var hash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(Candidate.ExecutablePath)));
        var configuredHash = fingerprintMatches switch
        {
            true => hash.ToLowerInvariant(),
            false => (hash[0] == '0' ? "1" : "0") + hash[1..],
            _ => null
        };
        var profile = Profile(versionMatches ? FileVersion : FileVersion + ".0", configuredHash);
        var memory = new FixtureMemory();

        var report = await GameUpdateCheck.InspectAsync(profile, Candidate, memory);

        Assert.Equal(new ExecutableIdentity(FileVersion, hash), report.Identity);
        Assert.Equal(versionMatches, report.VersionMatches);
        Assert.Equal(fingerprintMatches, report.FingerprintMatches);
        Assert.Equal(versionMatches && fingerprintMatches != false, report.BuildMatches);
        Assert.Null(report.GuardError);
        Assert.Collection(report.Cheats,
            readable =>
            {
                Assert.Equal("health", readable.Id);
                Assert.Equal(new CheatPreview(0x1040, "72"), readable.Preview);
                Assert.Null(readable.Error);
            },
            failed =>
            {
                Assert.Equal("gold", failed.Id);
                Assert.Null(failed.Preview);
                Assert.Equal("The stored address could not be read.", failed.Error);
            });
        Assert.Equal(2, memory.CheatReads);
    }

    [Fact]
    public async Task RejectsTheLayoutBeforeReadingCheatValues()
    {
        var memory = new FixtureMemory { Marker = 48 };

        var report = await GameUpdateCheck.InspectAsync(Profile(FileVersion), Candidate, memory);

        Assert.Contains("memory layout check failed", report.GuardError);
        Assert.All(report.Cheats, cheat =>
        {
            Assert.Null(cheat.Preview);
            Assert.Contains("Skipped", cheat.Error);
        });
        Assert.Equal(0, memory.CheatReads);
    }

    [Fact]
    public async Task CancellationDuringGuardValidationPreventsCheatReads()
    {
        using var stop = new CancellationTokenSource();
        var memory = new FixtureMemory { OnGuardRead = stop.Cancel };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            GameUpdateCheck.InspectAsync(Profile(FileVersion), Candidate, memory, stop.Token));

        Assert.Equal(0, memory.CheatReads);
    }

    [Fact]
    public void DraftUsesExactObservedIdentityAndLeavesCheatAddressesForReview()
    {
        var oldHash = new string('A', 64);
        var profile = Profile(FileVersion, oldHash);
        var observedHash = new string('B', 64);
        var observed = new ExecutableIdentity("2.0.0.0", observedHash);

        var draft = GameUpdateCheck.CreateDraft(profile, observed, "fixture-update");

        Assert.Equal("fixture-update", draft.Id);
        Assert.Equal("fixture", profile.Id);
        Assert.Equal([FileVersion], profile.Compatibility.FileVersions);
        Assert.Equal([oldHash], profile.Compatibility.Sha256);
        Assert.Equal([observed.FileVersion], draft.Compatibility.FileVersions);
        Assert.Equal([observedHash], draft.Compatibility.Sha256);
        Assert.Equal(Guard, draft.Compatibility.LayoutGuard);
        Assert.All(profile.Cheats, cheat => Assert.True(cheat.Verified));
        Assert.Equal(profile.Cheats.Select(cheat => cheat with { Verified = false }), draft.Cheats);
        Assert.Throws<TrainerException>(() => GameUpdateCheck.CreateDraft(profile, observed, profile.Id));
    }

    [WindowsFact]
    public async Task ReadsTheControlledFixtureWithoutChangingItsState()
    {
        await using var fixture = await RunningFixture.StartAsync();
        var catalog = new WindowsProcessCatalog();
        var candidate = Assert.IsType<ProcessCandidate>(catalog.FindById(fixture.Id));
        var profile = ProfileStore.Read(Path.Combine(AppContext.BaseDirectory, "profiles", "controlled-target.json"));
        var state = await fixture.GetStateAsync();

        await using (var session = new ProcessSession(catalog.Connect(candidate)))
        {
            var memory = new WindowsMemoryService(session);
            var report = await GameUpdateCheck.InspectAsync(profile, candidate, memory, session.Ended);

            Assert.True(report.BuildMatches);
            Assert.Null(report.GuardError);
            Assert.All(report.Cheats, cheat => Assert.NotNull(cheat.Preview));
        }

        Assert.Equal(state, await fixture.GetStateAsync());
        await fixture.QuitAsync();
    }

    private static GameProfile Profile(string version, string? hash = null) =>
        new(1, "fixture", "Fixture", "", Candidate.ExecutableName, new([version], hash is null ? null : [hash], Guard),
        [
            new("health", "Health", "", CheatKind.Set, MemoryValueType.Int32, "100",
                new([], Candidate.ExecutableName, 64), Verified: true),
            new("gold", "Gold", "", CheatKind.Increment, MemoryValueType.Int32, "5",
                new([], Candidate.ExecutableName, 80), Verified: true)
        ]);

    private sealed class FixtureMemory : IMemoryService
    {
        public ulong Marker { get; init; } = 47;
        public Action? OnGuardRead { get; init; }
        public int CheatReads { get; private set; }

        public T Read<T>(ulong address) where T : unmanaged
        {
            if (address == 0x1010)
            {
                OnGuardRead?.Invoke();
                return (T)(object)Marker;
            }

            CheatReads++;
            if (address == 0x1040)
                return (T)(object)72;

            Assert.Equal(0x1050UL, address);
            throw new TrainerException("The stored address could not be read.");
        }

        public void Write<T>(ulong address, T value) where T : unmanaged =>
            throw new InvalidOperationException("The update checker performed a write.");

        public MemoryModule GetModule(string executableName) => new(0x1000, 256);
    }
}
