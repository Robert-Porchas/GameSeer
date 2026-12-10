using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Trainer.Windows.Interop;

[StructLayout(LayoutKind.Sequential)]
internal struct MemoryBasicInformation
{
    internal nint BaseAddress;
    internal nint AllocationBase;
    internal uint AllocationProtect;
    internal ushort PartitionId;
    internal nuint RegionSize;
    internal uint State;
    internal uint Protect;
    internal uint Type;
}

[StructLayout(LayoutKind.Sequential)]
internal struct ModuleInformation
{
    internal nint BaseAddress;
    internal uint SizeOfImage;
    internal nint EntryPoint;
}

internal static partial class NativeMethods
{
    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ReadProcessMemory(SafeProcessHandle process, nint address,
        [Out] byte[] buffer, nuint length, out nuint bytesRead);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WriteProcessMemory(SafeProcessHandle process, nint address,
        [In] byte[] buffer, nuint length, out nuint bytesWritten);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    internal static extern nuint VirtualQueryEx(SafeProcessHandle process, nint address,
        out MemoryBasicInformation information, nuint length);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool K32EnumProcessModulesEx(SafeProcessHandle process, [Out] nint[] modules,
        uint bufferSize, out uint requiredSize, uint filter);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    internal static extern uint K32GetModuleBaseNameW(SafeProcessHandle process, nint module,
        StringBuilder name, uint capacity);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool K32GetModuleInformation(SafeProcessHandle process, nint module,
        out ModuleInformation information, uint length);
}
