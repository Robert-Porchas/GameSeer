using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Trainer.Core;
using Trainer.Core.Abstractions;
using Trainer.Core.Models;
using Trainer.Windows.Interop;

namespace Trainer.Windows.Processes;

public sealed class WindowsProcessCatalog(IDiagnostics? diagnostics = null) : IProcessCatalog
{
    private const int AccessDenied = 5;
    private const int InvalidParameter = 87;
    private const int InsufficientBuffer = 122;
    private const ushort Amd64Machine = 0x8664;
    private const uint WaitSignaled = 0;
    private const uint WaitTimeout = 258;
    private const int MaxImagePathCapacity = 32768;

    public IReadOnlyList<ProcessCandidate> FindByExecutable(string executableName)
    {
        EnsureSupported();
        if (string.IsNullOrWhiteSpace(executableName) ||
            executableName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            !executableName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
            executableName.Length == ".exe".Length)
        {
            throw new ArgumentException("Specify an executable filename ending in .exe.", nameof(executableName));
        }

        var processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(executableName));
        try
        {
            var matches = new List<ProcessCandidate>();
            foreach (var process in processes)
            {
                var candidate = FindById(process.Id);
                if (candidate is not null &&
                    candidate.ExecutableName.Equals(executableName, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(candidate);
                }
            }

            return matches.OrderBy(candidate => candidate.Id).ToArray();
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }

    public ProcessCandidate? FindById(int processId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(processId);
        try
        {
            using var handle = Open(processId, ProcessAccess.QueryLimitedInformation | ProcessAccess.Synchronize);
            return DescribeLiveProcess(handle, processId);
        }
        catch (TrainerException error) when (error.InnerException is Win32Exception
            { NativeErrorCode: AccessDenied or InvalidParameter } native)
        {
            if (native.NativeErrorCode == AccessDenied)
                diagnostics?.Write(new(DiagnosticLevel.Warning, "process.access.denied", error.Message, processId));

            return null;
        }
    }

    public IProcessConnection Connect(ProcessCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        var handle = OpenForCandidate(candidate, ProcessAccess.None);
        try
        {
            var current = DescribeLiveProcess(handle, candidate.Id);
            if (current is null ||
                !string.Equals(current.ExecutablePath, candidate.ExecutablePath, StringComparison.OrdinalIgnoreCase))
                throw new TrainerException("The process exited or its executable changed. Select the process again.");

            if (!NativeMethods.IsWow64Process2(handle, out var processMachine, out var nativeMachine))
                throw NativeFailure("Query process architecture");

            if (processMachine != 0 || nativeMachine != Amd64Machine)
                throw new TrainerException("Select a native Windows x64 process.");

            diagnostics?.Write(new(DiagnosticLevel.Information, "process.attached",
                $"Attached to {candidate.ExecutableName}.", candidate.Id));
            return new Connection(handle, candidate);
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    internal static SafeProcessHandle OpenForCandidate(ProcessCandidate candidate, ProcessAccess rights)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(candidate.Id);
        var handle = Open(candidate.Id, rights | ProcessAccess.QueryLimitedInformation | ProcessAccess.Synchronize);
        try
        {
            if (CreationTime(handle) != candidate.CreationFileTime || !IsAlive(handle))
                throw new TrainerException("The selected process has exited or its PID was reused.");

            return handle;
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    internal static bool IsAlive(SafeProcessHandle handle) => NativeMethods.WaitForSingleObject(handle, 0) switch
    {
        WaitTimeout => true,
        WaitSignaled => false,
        _ => throw NativeFailure("Check process lifetime")
    };

    internal static TrainerException NativeFailure(string operation, int? errorCode = null)
    {
        var native = new Win32Exception(errorCode ?? Marshal.GetLastPInvokeError());
        return new TrainerException($"{operation} failed ({native.NativeErrorCode}). {native.Message}", native);
    }

    private static SafeProcessHandle Open(int processId, ProcessAccess access)
    {
        EnsureSupported();
        var handle = NativeMethods.OpenProcess(access, false, processId);
        if (!handle.IsInvalid)
            return handle;

        var error = NativeFailure($"Open process {processId}");
        handle.Dispose();
        throw error;
    }

    private static long CreationTime(SafeProcessHandle handle)
    {
        if (!NativeMethods.GetProcessTimes(handle, out var time, out _, out _, out _))
            throw NativeFailure("Query process creation time");

        return time;
    }

    private static ProcessCandidate? DescribeLiveProcess(SafeProcessHandle handle, int processId)
    {
        if (!IsAlive(handle))
            return null;

        try
        {
            var path = GetImagePath(handle);
            var creation = CreationTime(handle);
            return IsAlive(handle) ? new(processId, creation, path) : null;
        }
        catch (TrainerException) when (!IsAlive(handle))
        {
            return null;
        }
    }

    private static string GetImagePath(SafeProcessHandle handle)
    {
        var image = new StringBuilder(1024);
        var length = image.Capacity;
        if (NativeMethods.QueryFullProcessImageNameW(handle, 0, image, ref length))
            return image.ToString();

        var error = Marshal.GetLastPInvokeError();
        if (error != InsufficientBuffer)
            throw NativeFailure("Query process executable", error);

        image.EnsureCapacity(MaxImagePathCapacity);
        length = image.Capacity;
        if (!NativeMethods.QueryFullProcessImageNameW(handle, 0, image, ref length))
            throw NativeFailure("Query process executable");

        return image.ToString();
    }

    private static void EnsureSupported()
    {
        if (!TrainerPlatform.IsSupported)
            throw new PlatformNotSupportedException("GameSeer requires Windows x64.");
    }

    private sealed class Connection(SafeProcessHandle handle, ProcessCandidate process) : IProcessConnection
    {
        public ProcessCandidate Process { get; } = process;
        public bool IsAlive => WindowsProcessCatalog.IsAlive(handle);
        public void Dispose() => handle.Dispose();
    }
}
