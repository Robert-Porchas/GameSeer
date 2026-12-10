using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Trainer.Windows.Interop;

[Flags]
internal enum ProcessAccess : uint
{
    None = 0,
    VirtualMemoryOperation = 0x0008,
    VirtualMemoryRead = 0x0010,
    VirtualMemoryWrite = 0x0020,
    QueryInformation = 0x0400,
    QueryLimitedInformation = 0x1000,
    Synchronize = 0x00100000
}

internal static partial class NativeMethods
{
    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    internal static extern SafeProcessHandle OpenProcess(ProcessAccess access,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int processId);

    // A FILETIME contains two DWORDs in low-to-high order, matching an Int64 on Windows x64.
    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetProcessTimes(SafeProcessHandle process, out long creation,
        out long exit, out long kernel, out long user);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool QueryFullProcessImageNameW(SafeProcessHandle process, uint flags,
        StringBuilder imageName, ref int length);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsWow64Process2(SafeProcessHandle process, out ushort processMachine,
        out ushort nativeMachine);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    internal static extern uint WaitForSingleObject(SafeProcessHandle handle, uint milliseconds);
}
