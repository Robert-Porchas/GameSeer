using Trainer.Core.Abstractions;
using Trainer.Core.Models;

namespace Trainer.Core.Memory;

public static class PointerPath
{
    public static ulong Resolve(IMemoryService memory, ulong root, IReadOnlyList<long> offsets)
    {
        var current = Add(root, 0);
        foreach (var offset in offsets)
            current = Add(memory.Read<ulong>(current), offset);

        return current;
    }

    public static ulong ResolveModule(IMemoryService memory, string moduleName, long rootOffset,
        IReadOnlyList<long> offsets, int valueSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(valueSize);
        var module = memory.GetModule(moduleName);
        var rootSize = offsets.Count > 0 ? sizeof(ulong) : valueSize;
        if (rootOffset < 0 || rootOffset > (long)module.Size - rootSize)
            throw new TrainerException($"The configured root address is outside {moduleName}.");

        return Resolve(memory, Add(module.BaseAddress, rootOffset), offsets);
    }

    public static ulong Add(ulong address, long offset)
    {
        if (address is 0 or > long.MaxValue)
            throw new TrainerException("The base pointer is outside the valid user address range.");

        try
        {
            var result = checked((long)address + offset);
            if (result <= 0)
                throw new TrainerException("The resolved address is outside the valid user address range.");

            return (ulong)result;
        }
        catch (OverflowException error)
        {
            throw new TrainerException("The address calculation overflowed.", error);
        }
    }
}
