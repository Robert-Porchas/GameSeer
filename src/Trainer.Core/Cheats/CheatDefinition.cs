using Trainer.Core.Abstractions;

namespace Trainer.Core.Cheats;

public sealed record CheatDefinition(string Id, ICheatBehavior Behavior, Func<ulong> ResolveAddress);

public interface ICheatBehavior
{
    TimeSpan? RepeatInterval { get; }
    void Execute(IMemoryService memory, ulong address, CheatValue value);
}

public sealed class SetValueCheat : ICheatBehavior
{
    public TimeSpan? RepeatInterval => null;
    public void Execute(IMemoryService memory, ulong address, CheatValue value) => value.Write(memory, address);
}

public sealed class IncrementValueCheat : ICheatBehavior
{
    public TimeSpan? RepeatInterval => null;
    public void Execute(IMemoryService memory, ulong address, CheatValue value) => value.Increment(memory, address);
}

public sealed class FreezeValueCheat : ICheatBehavior
{
    public FreezeValueCheat(TimeSpan interval)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(interval, TimeSpan.FromMilliseconds(20));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(interval, TimeSpan.FromSeconds(60));
        RepeatInterval = interval;
    }

    public TimeSpan? RepeatInterval { get; }
    public void Execute(IMemoryService memory, ulong address, CheatValue value) => value.Write(memory, address);
}

public enum CheatState { Inactive, Active, Faulted }

public sealed record CheatStatus(CheatState State, string? Error = null);

public readonly record struct CheatActivationResult(bool Succeeded, bool IsActive, string Message);
