using System.Runtime.InteropServices;
using Trainer.Core.Models;
using Trainer.Core.Sessions;
using Trainer.Windows.Memory;
using Trainer.Windows.Processes;

namespace Trainer.Windows.Tests;

public sealed class MemoryPrimitiveTests
{
    [WindowsFact]
    public async Task RoundTripsEachPrimitiveInOwnedWritableMemory()
    {
        var catalog = new WindowsProcessCatalog();
        var process = Assert.IsType<ProcessCandidate>(catalog.FindById(Environment.ProcessId));
        await using var session = new ProcessSession(catalog.Connect(process));
        var memory = new WindowsMemoryService(session);
        var buffer = Marshal.AllocHGlobal(sizeof(ulong));
        try
        {
            var address = (ulong)(nuint)buffer;
            RoundTrip(memory, address, (byte)0xFE);
            RoundTrip(memory, address, (sbyte)-11);
            RoundTrip(memory, address, (short)-12_345);
            RoundTrip(memory, address, (ushort)54_321);
            RoundTrip(memory, address, 2_000_000_000);
            RoundTrip(memory, address, 4_000_000_000U);
            RoundTrip(memory, address, -8_000_000_000L);
            RoundTrip(memory, address, 16_000_000_000UL);
            RoundTrip(memory, address, 1.25f);
            RoundTrip(memory, address, -1234.875);
            Assert.Throws<TrainerException>(() => memory.Read<decimal>(address));
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static void RoundTrip<T>(WindowsMemoryService memory, ulong address, T value) where T : unmanaged
    {
        memory.Write(address, value);
        Assert.Equal(value, memory.Read<T>(address));
    }
}
