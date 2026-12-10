using Trainer.Core.Memory;
using Trainer.Core.Models;
using Trainer.Core.Sessions;
using Trainer.Games.Fixture;
using Trainer.Windows.Memory;
using Trainer.Windows.Processes;
using Trainer.Windows.Tests;

namespace Trainer.IntegrationTests;

public sealed class MemoryFixtureTests
{
    [WindowsFact]
    public async Task ReadsAndWritesFixtureDataAndStopsAfterExit()
    {
        await using var fixture = await RunningFixture.StartAsync();
        var catalog = new WindowsProcessCatalog();
        var candidate = Assert.IsType<ProcessCandidate>(catalog.FindById(fixture.Id));
        Assert.Contains(candidate, catalog.FindByExecutable(ControlledFixture.ExecutableName));
        await using var session = new ProcessSession(catalog.Connect(candidate));
        var memory = new WindowsMemoryService(session);

        var root = ControlledFixture.FindRoot(candidate, memory);
        var module = memory.GetModule(ControlledFixture.ExecutableName);
        Assert.True(module.BaseAddress > 0);
        Assert.True(module.Size > 0);
        var health = PointerPath.Resolve(memory, root, [8]);
        var stamina = PointerPath.Resolve(memory, root, [16]);
        var experience = PointerPath.Resolve(memory, root, [32]);

        Assert.Equal(100, memory.Read<int>(health));
        Assert.Equal(100f, memory.Read<float>(stamina));
        Assert.Equal(1000L, memory.Read<long>(experience));
        memory.Write(health, 89);
        memory.Write(stamina, 66.5f);
        memory.Write(experience, 900_000_000_001L);
        var state = await fixture.GetStateAsync();
        Assert.Equal(89, state.Health);
        Assert.Equal(66.5f, state.Stamina);
        Assert.Equal(900_000_000_001L, state.Experience);
        Assert.Throws<TrainerException>(() => memory.Read<int>(1));
        Assert.Throws<TrainerException>(() => memory.Write(1, 7));
        Assert.Throws<TrainerException>(() => memory.Write(module.BaseAddress, (byte)0));

        await fixture.QuitAsync();
        Assert.Throws<TrainerException>(() => memory.Read<int>(health));
        Assert.Throws<TrainerException>(() => memory.Write(health, 1));
    }
}
