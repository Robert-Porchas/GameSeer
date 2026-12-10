using System.ComponentModel;
using System.Runtime.InteropServices;
using Trainer.Core.Hotkeys;
using Trainer.Core.Models;
using Trainer.Windows.Hotkeys;

namespace Trainer.Windows.Tests;

public sealed class HotkeyServiceTests
{
    private const int HotkeyMessage = 0x0312;

    [WindowsFact]
    public void RejectsConflictsAndReleasesNativeRegistrations()
    {
        using var firstWindow = new TestWindow();
        using var secondWindow = new TestWindow();
        using var first = new WindowsHotkeyService(firstWindow.Handle);
        using var second = new WindowsHotkeyService(secondWindow.Handle);
        var chord = HotkeyChord.Parse("Ctrl+Alt+Shift+F24");

        using var registration = first.Register(chord, Ignore);
        Assert.Contains("already registered for GameSeer", Assert.Throws<TrainerException>(() =>
            first.Register(chord, Ignore)).Message);
        var conflict = Assert.Throws<TrainerException>(() => second.Register(chord, Ignore));
        Assert.Equal(1409, Assert.IsType<Win32Exception>(conflict.InnerException).NativeErrorCode);

        registration.Dispose();
        using var secondRegistration = second.Register(chord, Ignore);
        second.Dispose();
        using var replacement = first.Register(chord, Ignore);
    }

    [WindowsFact]
    public void DispatchesOnlyMatchingCurrentMessagesAndHonorsFocusScope()
    {
        using var window = new TestWindow();
        using var service = new WindowsHotkeyService(window.Handle);
        var chord = HotkeyChord.Parse("Ctrl+Alt+Shift+F23");
        var payload = (nint)((chord.VirtualKey << 16) | (int)chord.Modifiers);
        var count = 0;

        using var scoped = service.Register(chord, () => count++, foregroundProcessId: int.MaxValue);
        Assert.True(service.HandleMessage(HotkeyMessage, 0, payload));
        Assert.Equal(0, count);

        scoped.Dispose();
        using var global = service.Register(chord, () => count++);
        Assert.False(service.HandleMessage(HotkeyMessage, 0, payload));
        Assert.False(service.HandleMessage(HotkeyMessage, 1, payload + 1));
        Assert.True(service.HandleMessage(HotkeyMessage, 1, payload));
        Assert.Equal(1, count);
    }

    private static void Ignore() { }

    private sealed class TestWindow : IDisposable
    {
        private static readonly nint MessageOnlyParent = -3;

        public TestWindow()
        {
            Handle = CreateWindowExW(0, "STATIC", "GameSeer hotkey test", 0, 0, 0, 0, 0,
                MessageOnlyParent, 0, 0, 0);
            if (Handle == 0)
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        public nint Handle { get; }

        public void Dispose()
        {
            if (!DestroyWindow(Handle))
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern nint CreateWindowExW(uint extendedStyle, string className, string windowName,
            uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyWindow(nint window);
    }
}
