using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Trainer.Core;
using Trainer.Core.Abstractions;
using Trainer.Core.Hotkeys;
using Trainer.Core.Models;
using Trainer.Windows.Interop;

namespace Trainer.Windows.Hotkeys;

/// <summary>Owns global hotkey registrations for one window and its owning thread.</summary>
public sealed class WindowsHotkeyService : IHotkeyService
{
    private const int HotkeyMessage = 0x0312;
    private const uint NoRepeat = 0x4000;
    private const int LastApplicationId = 0xBFFF;
    private const int HotkeyAlreadyRegistered = 1409;
    private const int HotkeyNotRegistered = 1419;

    private readonly nint _window;
    private readonly uint _threadId;
    private readonly IDiagnostics? _diagnostics;
    private readonly Dictionary<int, Registration> _registrations = [];
    private int _nextId;
    private bool _disposed;

    public WindowsHotkeyService(nint hwnd, IDiagnostics? diagnostics = null)
    {
        if (!TrainerPlatform.IsSupported)
            throw new PlatformNotSupportedException("GameSeer hotkeys require Windows x64.");

        _threadId = NativeMethods.GetCurrentThreadId();
        if (hwnd == 0 || NativeMethods.GetWindowThreadProcessId(hwnd, out _) != _threadId)
            throw new ArgumentException("Use a window owned by the current thread.", nameof(hwnd));

        _window = hwnd;
        _diagnostics = diagnostics;
    }

    public IDisposable Register(HotkeyChord chord, Action callback, int? foregroundProcessId = null)
    {
        VerifyThread();
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(callback);
        if (foregroundProcessId is <= 0)
            throw new ArgumentOutOfRangeException(nameof(foregroundProcessId));
        if (!chord.IsSupported)
            throw new TrainerException($"The hotkey {chord} is unsupported.");
        if (_registrations.Values.Any(registration => registration.Chord == chord))
            throw new TrainerException($"The hotkey {chord} is already registered for GameSeer.");

        var id = TakeIdentifier();
        var registration = new Registration(this, id, chord, callback, foregroundProcessId);
        if (!NativeMethods.RegisterHotKey(_window, id, (uint)chord.Modifiers | NoRepeat, (uint)chord.VirtualKey))
        {
            var error = new Win32Exception(Marshal.GetLastPInvokeError());
            if (error.NativeErrorCode == HotkeyAlreadyRegistered)
                throw new TrainerException($"Windows already assigned {chord}. Choose another hotkey.", error);

            throw new TrainerException($"Could not register {chord} with Windows. {error.Message}", error);
        }

        _registrations.Add(id, registration);
        return registration;
    }

    /// <summary>Dispatches an owned WM_HOTKEY message from the window procedure.</summary>
    public bool HandleMessage(int message, nint wParam, nint lParam)
    {
        if (message != HotkeyMessage)
            return false;

        VerifyThread();
        if (wParam is < 0 or > LastApplicationId ||
            !_registrations.TryGetValue((int)wParam, out var registration) ||
            registration.Callback is not { } callback)
            return false;

        // Each new registration starts with a fresh ID. Verify the payload as well when IDs wrap.
        var payload = (uint)lParam;
        var modifiers = (HotkeyModifiers)(payload & 0xFFFF & ~NoRepeat);
        if (registration.Chord != new HotkeyChord(modifiers, (int)(payload >> 16)))
            return false;

        if (registration.ForegroundProcessId is not { } processId || HasForegroundWindow(processId))
        {
            try
            {
                callback();
            }
            catch (Exception error)
            {
                Report(new(DiagnosticLevel.Error, "hotkey.callback.failed",
                    $"The hotkey {registration.Chord} failed. {error.Message}", registration.ForegroundProcessId));
            }
        }

        return true;
    }

    public void Dispose()
    {
        VerifyThread();
        if (_disposed)
            return;

        _disposed = true;
        foreach (var registration in _registrations.Values.ToArray())
            Release(registration);

        _registrations.Clear();
    }

    private int TakeIdentifier()
    {
        if (_registrations.Count > LastApplicationId)
            throw new TrainerException("Windows has no available GameSeer hotkey IDs.");

        while (_registrations.ContainsKey(_nextId))
            AdvanceIdentifier();

        var id = _nextId;
        AdvanceIdentifier();
        return id;
    }

    private void AdvanceIdentifier() => _nextId = _nextId == LastApplicationId ? 0 : _nextId + 1;

    private static bool HasForegroundWindow(int expectedProcessId)
    {
        var foreground = NativeMethods.GetForegroundWindow();
        return foreground != 0 && NativeMethods.GetWindowThreadProcessId(foreground, out var processId) != 0 &&
            processId == (uint)expectedProcessId;
    }

    private void Release(Registration registration)
    {
        VerifyThread();
        if (_registrations.GetValueOrDefault(registration.Id) != registration)
            return;

        registration.Callback = null;
        if (NativeMethods.UnregisterHotKey(_window, registration.Id))
        {
            _registrations.Remove(registration.Id);
            return;
        }

        var error = new Win32Exception(Marshal.GetLastPInvokeError());
        if (error.NativeErrorCode == HotkeyNotRegistered)
        {
            _registrations.Remove(registration.Id);
            return;
        }

        // Keep the disabled registration until shutdown so its native release can be retried.
        Report(new(DiagnosticLevel.Warning, "hotkey.release.failed",
            $"Could not release {registration.Chord} with Windows. {error.Message}"));
    }

    private void VerifyThread()
    {
        if (NativeMethods.GetCurrentThreadId() != _threadId)
            throw new InvalidOperationException("Use the window's owning thread to manage its hotkeys.");
    }

    private void Report(DiagnosticEntry entry)
    {
        if (_diagnostics is null)
            Trace.WriteLine($"{entry.Event} {entry.Message}");
        else
            _diagnostics.Write(entry);
    }

    private sealed class Registration(WindowsHotkeyService owner, int id, HotkeyChord chord,
        Action callback, int? foregroundProcessId) : IDisposable
    {
        public int Id { get; } = id;
        public HotkeyChord Chord { get; } = chord;
        public Action? Callback { get; set; } = callback;
        public int? ForegroundProcessId { get; } = foregroundProcessId;

        public void Dispose() => owner.Release(this);
    }
}
