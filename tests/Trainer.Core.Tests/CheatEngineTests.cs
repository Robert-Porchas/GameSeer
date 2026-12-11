using System.Collections.Concurrent;
using Trainer.Core.Abstractions;
using Trainer.Core.Cheats;
using Trainer.Core.Models;
using Trainer.Core.Sessions;

namespace Trainer.Core.Tests;

public sealed class CheatEngineTests
{
    private static readonly CheatValue Value = CheatValue.Parse(MemoryValueType.Int32, "100");

    [Fact]
    public async Task OneTimeActionsUseConfiguredValuesAndRemainInactive()
    {
        await using var session = new ProcessSession(new Connection());
        var memory = new Memory();
        await using var engine = new CheatEngine(session, memory);

        var set = await engine.ToggleAsync(new("gold", new SetValueCheat(), () => 8), Value);
        var increment = await engine.ToggleAsync(new("experience", new IncrementValueCheat(), () => 8), Value);
        Assert.True(set.Succeeded);
        Assert.False(set.IsActive);
        Assert.True(increment.Succeeded);
        Assert.False(increment.IsActive);
        Assert.Equal(200, memory.Read<int>(8));
    }

    [Fact]
    public async Task ConcurrentTogglesHaveOneLoopAndDisableAllWaitsForIt()
    {
        await using var session = new ProcessSession(new Connection());
        var memory = new Memory();
        await using var engine = new CheatEngine(session, memory);
        var health = new CheatDefinition("health", new FreezeValueCheat(TimeSpan.FromMilliseconds(20)), () => 8);

        var results = await Task.WhenAll(Task.Run(() => engine.ToggleAsync(health, Value)),
            Task.Run(() => engine.ToggleAsync(health, Value)));
        Assert.Single(results, result => result.IsActive);
        Assert.All(results, result => Assert.True(result.Succeeded));
        Assert.Equal(CheatState.Inactive, engine.GetStatus(health.Id).State);

        Assert.True((await engine.ToggleAsync(health, Value)).IsActive);
        memory.Write(8, 20);
        await WaitUntilAsync(() => memory.Read<int>(8) == 100);

        await engine.DisableAllAsync();
        Assert.Equal(CheatState.Inactive, engine.GetStatus(health.Id).State);
        memory.Write(8, 20);
        await Task.Delay(65);
        Assert.Equal(20, memory.Read<int>(8));
    }

    [Fact]
    public async Task CancellationDuringAddressResolutionPreventsTheWrite()
    {
        await using var session = new ProcessSession(new Connection());
        var memory = new Memory();
        await using var engine = new CheatEngine(session, memory);
        using var cancel = new CancellationTokenSource();
        var cheat = new CheatDefinition("gold", new SetValueCheat(), () =>
        {
            cancel.Cancel();
            return 8;
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => engine.ToggleAsync(cheat, Value, cancel.Token));
        Assert.Equal(0, memory.Read<int>(8));
    }

    [Fact]
    public async Task ExitStopsFreezeAndAWriteFailureBecomesVisible()
    {
        var connection = new Connection();
        await using var session = new ProcessSession(connection, checkInterval: TimeSpan.FromMilliseconds(5));
        var memory = new Memory();
        await using var engine = new CheatEngine(session, memory);
        var health = new CheatDefinition("health", new FreezeValueCheat(TimeSpan.FromMilliseconds(20)), () => 8);
        var invalid = await engine.ToggleAsync(new("invalid", new SetValueCheat(), () => 0), Value);
        Assert.False(invalid.Succeeded);
        Assert.Equal(CheatState.Faulted, engine.GetStatus("invalid").State);

        Assert.True((await engine.ToggleAsync(health, Value)).IsActive);
        connection.Alive = false;
        await WaitUntilAsync(() => engine.GetStatus(health.Id).State == CheatState.Inactive);
        Assert.False((await engine.ToggleAsync(health, Value)).Succeeded);
    }

    private static async Task WaitUntilAsync(Func<bool> predicate)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!predicate())
            await Task.Delay(5, timeout.Token);
    }

    private sealed class Connection : IProcessConnection
    {
        public volatile bool Alive = true;
        public ProcessCandidate Process { get; } = new(42, 1, "Fixture.exe");
        public bool IsAlive => Alive;
        public void Dispose() { }
    }

    private sealed class Memory : IMemoryService
    {
        private readonly ConcurrentDictionary<ulong, object> _values = new();

        public T Read<T>(ulong address) where T : unmanaged =>
            _values.TryGetValue(address, out var value) ? (T)value : default;

        public void Write<T>(ulong address, T value) where T : unmanaged
        {
            if (address == 0)
                throw new TrainerException("Invalid address.");

            _values[address] = value;
        }

        public MemoryModule GetModule(string executableName) => throw new NotSupportedException();
    }
}
