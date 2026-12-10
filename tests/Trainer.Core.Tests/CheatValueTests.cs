using System.Globalization;
using Trainer.Core.Abstractions;
using Trainer.Core.Cheats;
using Trainer.Core.Models;

namespace Trainer.Core.Tests;

public sealed class CheatValueTests
{
    private const ulong Address = 0x4000;

    [Theory]
    [InlineData(MemoryValueType.Byte, "255", byte.MaxValue, 1)]
    [InlineData(MemoryValueType.SByte, "-128", sbyte.MinValue, 1)]
    [InlineData(MemoryValueType.Int16, "-32768", short.MinValue, 2)]
    [InlineData(MemoryValueType.UInt16, "65535", ushort.MaxValue, 2)]
    [InlineData(MemoryValueType.Int32, "-2147483648", int.MinValue, 4)]
    [InlineData(MemoryValueType.UInt32, "4294967295", uint.MaxValue, 4)]
    [InlineData(MemoryValueType.Int64, "-9223372036854775808", long.MinValue, 8)]
    [InlineData(MemoryValueType.UInt64, "18446744073709551615", ulong.MaxValue, 8)]
    [InlineData(MemoryValueType.Float32, "1.5e2", 150f, 4)]
    [InlineData(MemoryValueType.Float64, "-1.25", -1.25d, 8)]
    public void WritesEachPrimitiveWithoutConversion(MemoryValueType type, string text, object expected, int size)
    {
        var memory = new MemorySlot(0);
        var value = CheatValue.Parse(type, text);

        value.Write(memory, Address);

        Assert.Equal(type, value.Type);
        Assert.Equal(size, value.Size);
        Assert.Equal(expected, memory.Value);
        Assert.Equal(1, memory.Writes);
    }

    [Theory]
    [InlineData(MemoryValueType.Byte, "256")]
    [InlineData(MemoryValueType.UInt16, "-1")]
    [InlineData(MemoryValueType.Int32, "-2147483649")]
    [InlineData(MemoryValueType.Int32, "1\0")]
    [InlineData(MemoryValueType.Float32, "1e100")]
    [InlineData(MemoryValueType.Float64, "NaN")]
    [InlineData(MemoryValueType.Float64, "Infinity")]
    public void RejectsInvalidAndOutOfRangeValues(MemoryValueType type, string text)
    {
        var error = Assert.Throws<TrainerException>(() => CheatValue.Parse(type, text));
        Assert.Contains(type.ToString(), error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ParsesFloatUsingInvariantCulture()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var memory = new MemorySlot(0);
            CheatValue.Parse(MemoryValueType.Float32, "1.5").Write(memory, Address);
            Assert.Equal(1.5f, memory.Value);
            Assert.Throws<TrainerException>(() => CheatValue.Parse(MemoryValueType.Float32, "1,5"));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Theory]
    [InlineData(MemoryValueType.UInt64, "1", ulong.MaxValue - 1, ulong.MaxValue)]
    [InlineData(MemoryValueType.Int32, "-20", 10, -10)]
    [InlineData(MemoryValueType.Float64, "0.75", 1.5d, 2.25d)]
    public void IncrementsTheValueInItsNativeType(MemoryValueType type, string text, object current, object expected)
    {
        var memory = new MemorySlot(current);
        CheatValue.Parse(type, text).Increment(memory, Address);

        Assert.Equal(expected, memory.Value);
        Assert.Equal(1, memory.Writes);
    }

    [Theory]
    [InlineData(MemoryValueType.Byte, "1", byte.MaxValue)]
    [InlineData(MemoryValueType.Int16, "-1", short.MinValue)]
    [InlineData(MemoryValueType.UInt64, "1", ulong.MaxValue)]
    [InlineData(MemoryValueType.Float32, "3.4028235e38", float.MaxValue)]
    [InlineData(MemoryValueType.Float64, "1", double.NaN)]
    public void IncrementRejectsOverflowAndNonFiniteValuesWithoutWriting(MemoryValueType type, string text, object current)
    {
        var memory = new MemorySlot(current);
        var value = CheatValue.Parse(type, text);

        Assert.Throws<TrainerException>(() => value.Increment(memory, Address));
        Assert.Equal(current, memory.Value);
        Assert.Equal(0, memory.Writes);
    }

    private sealed class MemorySlot(object value) : IMemoryService
    {
        public object Value { get; private set; } = value;
        public int Writes { get; private set; }

        public T Read<T>(ulong address) where T : unmanaged
        {
            Assert.Equal(Address, address);
            return Assert.IsType<T>(Value);
        }

        public void Write<T>(ulong address, T value) where T : unmanaged
        {
            Assert.Equal(Address, address);
            Value = value;
            Writes++;
        }

        public MemoryModule GetModule(string executableName) => throw new NotSupportedException();
    }
}
