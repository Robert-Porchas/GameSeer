using Trainer.Core.Abstractions;
using Trainer.Core.Memory;
using Trainer.Core.Models;

namespace Trainer.Core.Tests;

public sealed class PointerPathTests
{
    [Fact]
    public void ResolvesModuleAndSignedPointerOffsetsAboveFourGigabytes()
    {
        var memory = new PointerMemory();
        Assert.Equal(0x200000008UL, PointerPath.ResolveModule(memory, "Fixture.exe", 16, [24, -8], 4));
    }

    [Fact]
    public void RejectsOutOfModuleRootsAndNullPointers()
    {
        var memory = new PointerMemory();
        Assert.Throws<TrainerException>(() => PointerPath.ResolveModule(memory, "Fixture.exe", 60, [24], 4));
        Assert.Throws<TrainerException>(() => PointerPath.Resolve(memory, 0x100000028, [0]));
        Assert.Throws<TrainerException>(() => PointerPath.Add((ulong)long.MaxValue, 1));
        Assert.Throws<TrainerException>(() => PointerPath.Add(42, -42));
    }

    private sealed class PointerMemory : IMemoryService
    {
        public T Read<T>(ulong address) where T : unmanaged
        {
            ulong value = address switch
            {
                0x100000010UL => 0x100000020UL,
                0x100000038UL => 0x200000010UL,
                _ => 0UL
            };
            return (T)(object)value;
        }

        public void Write<T>(ulong address, T value) where T : unmanaged => throw new NotSupportedException();

        public MemoryModule GetModule(string executableName) => new(0x100000000, 64);
    }
}
