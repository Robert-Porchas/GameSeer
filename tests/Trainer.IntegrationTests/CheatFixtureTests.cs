using Trainer.Core.Cheats;
using Trainer.Core.Memory;
using Trainer.Core.Models;
using Trainer.Core.Sessions;
using Trainer.Games.Fixture;
using Trainer.Windows.Memory;
using Trainer.Windows.Processes;
using Trainer.Windows.Tests;

namespace Trainer.IntegrationTests;

public sealed class CheatFixtureTests
{
    [WindowsFact]
    public async Task FreezesHealthSetsGoldAndIncrementsExperience()
    {
        await using var fixture = await RunningFixture.StartAsync();
        var catalog = new WindowsProcessCatalog();
        var candidate = Assert.IsType<ProcessCandidate>(catalog.FindById(fixture.Id));
        await using var session = new ProcessSession(catalog.Connect(candidate));
        var memory = new WindowsMemoryService(session);
        var root = ControlledFixture.FindRoot(candidate, memory);
        await using var engine = new CheatEngine(session, memory);

        var health = new CheatDefinition("health", new FreezeValueCheat(TimeSpan.FromMilliseconds(25)),
            () => PointerPath.Resolve(memory, root, [8]));
        var gold = new CheatDefinition("gold", new SetValueCheat(),
            () => PointerPath.Resolve(memory, root, [20]));
        var xp = new CheatDefinition("experience", new IncrementValueCheat(),
            () => PointerPath.Resolve(memory, root, [32]));

        Assert.True((await engine.ToggleAsync(gold, CheatValue.Parse(MemoryValueType.Int32, "200"))).Succeeded);
        Assert.True((await engine.ToggleAsync(xp, CheatValue.Parse(MemoryValueType.Int64, "500"))).Succeeded);
        var state = await fixture.GetStateAsync();
        Assert.Equal(200, state.Gold);
        Assert.Equal(1500L, state.Experience);

        var value = CheatValue.Parse(MemoryValueType.Int32, "100");
        Assert.True((await engine.ToggleAsync(health, value)).IsActive);
        await fixture.GetStateAsync("step");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while ((await fixture.GetStateAsync()).Health < 100)
            await Task.Delay(10, timeout.Token);

        Assert.False((await engine.ToggleAsync(health, value)).IsActive);
        Assert.Equal(96, (await fixture.GetStateAsync("step")).Health);
        Assert.True((await engine.ToggleAsync(health, value)).IsActive);
        await engine.DisableAllAsync();
        Assert.Equal(96, (await fixture.GetStateAsync("step")).Health);
        await fixture.QuitAsync();
    }
}
