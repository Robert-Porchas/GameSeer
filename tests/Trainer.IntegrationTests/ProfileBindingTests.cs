using Trainer.Core.Abstractions;
using Trainer.Core.Cheats;
using Trainer.Core.Models;
using Trainer.Core.Profiles;
using Trainer.Games.Profiles;

namespace Trainer.IntegrationTests;

public sealed class ProfileBindingTests
{
    [Fact]
    public void BundledFixtureProfileMatchesSchema()
    {
        var profile = ProfileStore.Read(Path.Combine(AppContext.BaseDirectory, "profiles", "controlled-target.json"));

        Assert.Equal("1.0.0.0", Assert.Single(profile.Compatibility.FileVersions));
        Assert.Contains(profile.Cheats, cheat => cheat.Kind == CheatKind.Freeze);
        Assert.Contains(profile.Cheats, cheat => cheat.Kind == CheatKind.Set);
        Assert.Contains(profile.Cheats, cheat => cheat.Kind == CheatKind.Increment);
        Assert.All(profile.Cheats, cheat => Assert.True(cheat.Verified));
    }

    [Fact]
    public void AuthorizingAnActionRequiresTheSameAddressAsItsPreview()
    {
        ulong address = 0x1040;
        var action = new CheatDefinition("health", new SetValueCheat(), () => address);
        Assert.Throws<TrainerException>(() => ProfileCheats.RequirePreview(action, null).ResolveAddress());

        var authorized = ProfileCheats.RequirePreview(action, new CheatPreview(address, "72"));
        Assert.Equal(address, authorized.ResolveAddress());
        address = 0x1050;
        Assert.Contains("address changed", Assert.Throws<TrainerException>(() => authorized.ResolveAddress()).Message);
    }

    [Fact]
    public void ModuleGuardIsCheckedBeforeBindingAndBeforeEachResolution()
    {
        var guard = new LayoutGuard(new([], "Fixture.exe", 16), 47);
        var compatibility = new CompatibilityProfile(["1.0.0.0"], LayoutGuard: guard);
        var cheat = new CheatProfile("health", "Health", "", CheatKind.Set, MemoryValueType.Int32,
            "100", new([], "Fixture.exe", 64));
        var profile = new GameProfile(1, "fixture", "Fixture", "", "Fixture.exe", compatibility, [cheat]);
        var candidate = new ProcessCandidate(12, 34, "Fixture.exe");
        var memory = new GuardedMemory();

        Assert.Throws<TrainerException>(() => ProfileCheats.Create(profile, candidate, memory));
        memory.Marker = 47;
        var definitions = ProfileCheats.Create(profile, candidate, memory);
        Assert.Equal(0x1040UL, definitions[cheat.Id].ResolveAddress());
        Assert.Equal(new CheatPreview(0x1040, "72"), ProfileCheats.Preview(cheat, definitions[cheat.Id], memory));
        memory.Marker = 48;
        Assert.Throws<TrainerException>(() => ProfileCheats.Preview(cheat, definitions[cheat.Id], memory));
        Assert.Equal(0, memory.WriteCount);
    }

    private sealed class GuardedMemory : IMemoryService
    {
        public ulong Marker { get; set; }
        public int WriteCount { get; private set; }

        public T Read<T>(ulong address) where T : unmanaged
        {
            if (address == 0x1040UL)
                return (T)(object)72;

            Assert.Equal(0x1010UL, address);
            return (T)(object)Marker;
        }

        public void Write<T>(ulong address, T value) where T : unmanaged => WriteCount++;

        public MemoryModule GetModule(string executableName) => new(0x1000, 256);
    }
}
