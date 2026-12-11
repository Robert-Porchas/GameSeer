using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Trainer.Core.Abstractions;
using Trainer.Core.Models;

namespace Trainer.Core.Cheats;

public abstract class CheatValue
{
    private CheatValue(MemoryValueType type, int size)
    {
        Type = type;
        Size = size;
    }

    public MemoryValueType Type { get; }
    public int Size { get; }

    public static CheatValue Parse(MemoryValueType type, string text) => type switch
    {
        MemoryValueType.Byte => Parse<byte>(type, text),
        MemoryValueType.SByte => Parse<sbyte>(type, text),
        MemoryValueType.Int16 => Parse<short>(type, text),
        MemoryValueType.UInt16 => Parse<ushort>(type, text),
        MemoryValueType.Int32 => Parse<int>(type, text),
        MemoryValueType.UInt32 => Parse<uint>(type, text),
        MemoryValueType.Int64 => Parse<long>(type, text),
        MemoryValueType.UInt64 => Parse<ulong>(type, text),
        MemoryValueType.Float32 => Parse<float>(type, text, NumberStyles.Float),
        MemoryValueType.Float64 => Parse<double>(type, text, NumberStyles.Float),
        _ => throw new TrainerException($"Unsupported memory value type {type}.")
    };

    public abstract void Write(IMemoryService memory, ulong address);
    public abstract void Increment(IMemoryService memory, ulong address);
    public abstract string ReadText(IMemoryService memory, ulong address);

    private static CheatValue Parse<T>(MemoryValueType type, string text, NumberStyles style = NumberStyles.Integer)
        where T : unmanaged, INumberBase<T>
    {
        if (text.AsSpan().Contains('\0') ||
            !T.TryParse(text, style, CultureInfo.InvariantCulture, out var value) ||
            !T.IsFinite(value))
        {
            throw new TrainerException($"Enter a finite {type} value within its numeric range using invariant format.");
        }

        return new TypedValue<T>(type, value);
    }

    private sealed class TypedValue<T>(MemoryValueType type, T value)
        : CheatValue(type, Unsafe.SizeOf<T>()) where T : unmanaged, INumberBase<T>
    {
        public override void Write(IMemoryService memory, ulong address)
        {
            ArgumentNullException.ThrowIfNull(memory);
            memory.Write(address, value);
        }

        public override string ReadText(IMemoryService memory, ulong address)
        {
            ArgumentNullException.ThrowIfNull(memory);
            var current = memory.Read<T>(address);
            if (!T.IsFinite(current))
                throw new TrainerException($"The current {Type} value is non-finite.");

            return current.ToString(null, CultureInfo.InvariantCulture);
        }

        public override void Increment(IMemoryService memory, ulong address)
        {
            ArgumentNullException.ThrowIfNull(memory);
            var current = memory.Read<T>(address);
            if (!T.IsFinite(current))
                throw new TrainerException($"The current {Type} value is non-finite.");

            T updated;
            try
            {
                updated = checked(current + value);
            }
            catch (OverflowException error)
            {
                throw new TrainerException($"The increment exceeds the range for {Type}.", error);
            }

            if (!T.IsFinite(updated))
                throw new TrainerException($"The increment exceeds the range for {Type}.");

            memory.Write(address, updated);
        }
    }
}
