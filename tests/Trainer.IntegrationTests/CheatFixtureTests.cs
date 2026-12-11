using Trainer.Core.Cheats;
using Trainer.Core.Models;
using Trainer.Core.Profiles;
using Trainer.Core.Sessions;
using Trainer.Games.Profiles;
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
        var profile = ProfileStore.Read(Path.Combine(AppContext.BaseDirectory, "profiles", "controlled-target.json"));
        var definitions = ProfileCheats.Create(profile, candidate, memory);
        await using var engine = new CheatEngine(session, memory);

        var health = definitions["freeze-health"];
        var gold = definitions["set-gold"];
        var xp = definitions["add-experience"];
        var draft = profile.Cheats.Single(cheat => cheat.Id == gold.Id) with { Verified = false };
        var preview = ProfileCheats.Preview(draft, gold, memory);
        Assert.Equal("25", preview.Value);
        Assert.Equal(25, (await fixture.GetStateAsync()).Gold);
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
