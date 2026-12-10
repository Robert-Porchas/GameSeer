using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Trainer.Core.Abstractions;
using Trainer.Core.Models;
using Trainer.Core.Sessions;
using Trainer.Windows.Interop;
using Trainer.Windows.Processes;

namespace Trainer.Windows.Memory;

public sealed class WindowsMemoryService(ProcessSession session, IDiagnostics? diagnostics = null) : IMemoryService
{
    private const uint MemCommit = 0x1000;
    private const uint PageReadWrite = 0x04;
    private const uint PageWriteCopy = 0x08;
    private const uint ListModules64Bit = 0x02;
    private const int InitialModuleCapacity = 128;
    private const int MaxModuleCount = 16384;
    private const int MaxModuleEnumerationAttempts = 4;
    private const int ModuleNameCapacity = 1024;

    private static readonly nuint MemoryInformationSize = (nuint)Marshal.SizeOf<MemoryBasicInformation>();
    private static readonly uint ModuleInformationSize = (uint)Marshal.SizeOf<ModuleInformation>();

    private readonly ProcessSession _session = session ?? throw new ArgumentNullException(nameof(session));

    public T Read<T>(ulong address) where T : unmanaged
    {
        try
        {
            var size = GetPrimitiveSize<T>();
            var pointer = CheckedPointer(address, (ulong)size);
            using var handle = Open(ProcessAccess.VirtualMemoryRead);

            var bytes = new byte[size];
            if (!NativeMethods.ReadProcessMemory(handle, pointer, bytes, (nuint)size, out var transferred))
                throw WindowsProcessCatalog.NativeFailure($"Read {size} bytes at 0x{address:X} ({transferred} transferred)");

            if (transferred != (nuint)size)
                throw new TrainerException($"Incomplete memory read at 0x{address:X}. Read {transferred} of {size} bytes.");

            return MemoryMarshal.Read<T>(bytes);
        }
        catch (TrainerException exception)
        {
            Report("memory.read.failed", exception);
            throw;
        }
    }

    public void Write<T>(ulong address, T value) where T : unmanaged
    {
        try
        {
            var size = GetPrimitiveSize<T>();
            var pointer = CheckedPointer(address, (ulong)size);
            var bytes = new byte[size];
            MemoryMarshal.Write(bytes, in value);

            using var handle = Open(ProcessAccess.QueryInformation | ProcessAccess.VirtualMemoryOperation | ProcessAccess.VirtualMemoryWrite);
            CheckWritableDataRange(handle, pointer, address, size);
            EnsureActive();
            if (!NativeMethods.WriteProcessMemory(handle, pointer, bytes, (nuint)size, out var transferred))
                throw WindowsProcessCatalog.NativeFailure($"Write {size} bytes at 0x{address:X} ({transferred} transferred)");

            if (transferred != (nuint)size)
                throw new TrainerException($"Incomplete memory write at 0x{address:X}. Wrote {transferred} of {size} bytes.");
        }
        catch (TrainerException exception)
        {
            Report("memory.write.failed", exception);
            throw;
        }
    }

    public MemoryModule GetModule(string executableName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executableName);
        if (executableName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("Specify a module filename.", nameof(executableName));

        try
        {
            using var handle = Open(ProcessAccess.QueryInformation | ProcessAccess.VirtualMemoryRead);
            var module = FindModule(handle, executableName);
            if (!NativeMethods.K32GetModuleInformation(handle, module, out var information, ModuleInformationSize))
                throw WindowsProcessCatalog.NativeFailure($"Read module information for {executableName}");

            var address = (ulong)(nuint)information.BaseAddress;
            if (information.SizeOfImage == 0 || information.BaseAddress != module)
                throw new TrainerException($"Module {executableName} returned invalid image bounds.");

            CheckedPointer(address, information.SizeOfImage);
            return new MemoryModule(address, information.SizeOfImage);
        }
        catch (TrainerException exception)
        {
            Report("memory.module.failed", exception);
            throw;
        }
    }

    private SafeProcessHandle Open(ProcessAccess access)
    {
        EnsureActive();
        var handle = WindowsProcessCatalog.OpenForCandidate(_session.Process, access);
        if (_session.IsActive)
            return handle;

        handle.Dispose();
        throw new TrainerException("The process session has ended.");
    }

    private void EnsureActive()
    {
        if (!_session.IsActive)
            throw new TrainerException("The process session has ended.");
    }

    private void Report(string eventName, TrainerException exception) =>
        diagnostics?.Write(new(DiagnosticLevel.Warning, eventName, exception.Message, _session.Process.Id));

    private static int GetPrimitiveSize<T>() where T : unmanaged
    {
        var type = typeof(T);
        if (type == typeof(byte) || type == typeof(sbyte) ||
            type == typeof(short) || type == typeof(ushort) ||
            type == typeof(int) || type == typeof(uint) ||
            type == typeof(long) || type == typeof(ulong) ||
            type == typeof(float) || type == typeof(double))
            return Unsafe.SizeOf<T>();

        throw new TrainerException($"Memory access does not support {type.Name}.");
    }

    private static nint CheckedPointer(ulong address, ulong length)
    {
        const ulong MaxPositivePointer = long.MaxValue;
        if (address is 0 or > MaxPositivePointer || length == 0 || length - 1 > MaxPositivePointer - address)
            throw new TrainerException($"Invalid memory range at 0x{address:X} with length {length}.");

        return (nint)(long)address;
    }

    private static void CheckWritableDataRange(SafeProcessHandle handle, nint pointer, ulong address, int size)
    {
        var returned = NativeMethods.VirtualQueryEx(handle, pointer, out var information, MemoryInformationSize);
        if (returned == 0)
            throw WindowsProcessCatalog.NativeFailure($"Query memory at 0x{address:X}");

        if (returned != MemoryInformationSize || information.State != MemCommit ||
            information.Protect is not (PageReadWrite or PageWriteCopy))
            throw new TrainerException($"Address 0x{address:X} is outside committed, writable data memory.");

        var regionStart = (ulong)(nuint)information.BaseAddress;
        var regionSize = (ulong)information.RegionSize;
        if (address < regionStart || (ulong)size > regionSize || address - regionStart > regionSize - (ulong)size)
            throw new TrainerException($"The write at 0x{address:X} crosses a memory region boundary.");
    }

    private static nint FindModule(SafeProcessHandle handle, string executableName)
    {
        var modules = EnumerateModules(handle);
        var name = new StringBuilder(ModuleNameCapacity);
        nint match = 0;
        foreach (var module in modules)
        {
            name.Clear();
            var length = NativeMethods.K32GetModuleBaseNameW(handle, module, name, (uint)name.Capacity);
            if (length == 0)
                throw WindowsProcessCatalog.NativeFailure("Read module name");

            if (length >= name.Capacity - 1)
                throw new TrainerException("The process reported a truncated module name.");

            if (!string.Equals(executableName, name.ToString(), StringComparison.OrdinalIgnoreCase))
                continue;

            if (match != 0)
                throw new TrainerException($"More than one module is named {executableName}.");

            match = module;
        }

        if (match == 0)
            throw new TrainerException($"Module {executableName} was not found in the attached process.");

        return match;
    }

    private static ArraySegment<nint> EnumerateModules(SafeProcessHandle handle)
    {
        var modules = new nint[InitialModuleCapacity];
        var moduleHandleSize = (uint)IntPtr.Size;
        for (var attempt = 0; attempt < MaxModuleEnumerationAttempts; attempt++)
        {
            var bufferSize = (uint)modules.Length * moduleHandleSize;
            if (!NativeMethods.K32EnumProcessModulesEx(handle, modules, bufferSize, out var required, ListModules64Bit))
                throw WindowsProcessCatalog.NativeFailure("Enumerate process modules");

            if (required % moduleHandleSize != 0 || required / moduleHandleSize > MaxModuleCount)
                throw new TrainerException("The process reported an invalid module count.");

            var count = (int)(required / moduleHandleSize);
            if (count <= modules.Length)
                return new ArraySegment<nint>(modules, 0, count);

            modules = new nint[count];
        }

        throw new TrainerException("The module list kept changing during enumeration.");
    }
}
