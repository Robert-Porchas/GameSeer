using Trainer.Core.Abstractions;
using Trainer.Core.Cheats;
using Trainer.Core.Memory;
using Trainer.Core.Models;
using Trainer.Core.Profiles;
using Trainer.Games.Fixture;

namespace Trainer.Games.Profiles;

public sealed record CheatPreview(ulong Address, string Value);

public static class ProfileCheats
{
    public static CheatDefinition RequirePreview(CheatDefinition definition, CheatPreview? preview) =>
        definition with
        {
            ResolveAddress = () =>
            {
                if (preview is null)
                    throw new TrainerException("Preview the current value before applying this cheat.");

                var address = definition.ResolveAddress();
                if (address != preview.Address)
                    throw new TrainerException("The resolved address changed. Preview the current value again.");

                return address;
            }
        };

    public static CheatPreview Preview(CheatProfile cheat, CheatDefinition definition, IMemoryService memory)
    {
        if (cheat.Id != definition.Id)
            throw new ArgumentException("The preview definition must match the cheat.", nameof(definition));

        var type = CheatValue.Parse(cheat.ValueType, cheat.Value);
        var address = definition.ResolveAddress();
        return new CheatPreview(address, type.ReadText(memory, address));
    }

    public static IReadOnlyDictionary<string, CheatDefinition> Create(GameProfile profile,
        ProcessCandidate process, IMemoryService memory)
    {
        if (!string.Equals(profile.ExecutableName, process.ExecutableName, StringComparison.OrdinalIgnoreCase))
            throw new TrainerException("The selected process does not match the profile executable.");

        var fixture = profile.Cheats.Any(cheat => cheat.Address.Provider == "fixture");
        var fixtureRoot = fixture ? ControlledFixture.FindRoot(process, memory) : 0UL;

        void CheckGuard()
        {
            if (fixture)
                ControlledFixture.ValidateLayout(memory, fixtureRoot);

            if (profile.Compatibility.LayoutGuard is { } guard)
            {
                var address = ResolveModule(guard.Address, memory, sizeof(ulong));
                if (memory.Read<ulong>(address) != guard.Expected)
                    throw new TrainerException("The configured memory layout check failed.");
            }
        }

        CheckGuard();
        var definitions = new Dictionary<string, CheatDefinition>(StringComparer.Ordinal);
        foreach (var cheat in profile.Cheats)
        {
            var size = CheatValue.Parse(cheat.ValueType, cheat.Value).Size;
            if (cheat.Address.Provider == "fixture")
                ControlledFixture.ValidateField(cheat.Address.Offsets, cheat.ValueType);
            else if (profile.Compatibility.LayoutGuard is null)
                throw new TrainerException("Module-based cheats require a memory layout guard.");

            var definition = new CheatDefinition(cheat.Id, CreateBehavior(cheat), () =>
            {
                CheckGuard();
                return cheat.Address.Provider == "fixture"
                    ? PointerPath.Resolve(memory, fixtureRoot, cheat.Address.Offsets)
                    : ResolveModule(cheat.Address, memory, size);
            });
            definitions.Add(cheat.Id, definition);
        }

        return definitions;
    }

    private static ICheatBehavior CreateBehavior(CheatProfile cheat) => cheat.Kind switch
    {
        CheatKind.Set => new SetValueCheat(),
        CheatKind.Increment => new IncrementValueCheat(),
        CheatKind.Freeze => new FreezeValueCheat(TimeSpan.FromMilliseconds(cheat.FreezeIntervalMs ?? 100)),
        _ => throw new TrainerException($"Unsupported cheat behavior {cheat.Kind}.")
    };

    private static ulong ResolveModule(AddressProfile address, IMemoryService memory, int size) =>
        PointerPath.ResolveModule(memory, address.Module ?? throw new TrainerException("The address requires a module."),
            address.RootOffset ?? throw new TrainerException("The address requires a module offset."), address.Offsets, size);
}
