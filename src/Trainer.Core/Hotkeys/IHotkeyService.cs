namespace Trainer.Core.Hotkeys;

public interface IHotkeyService : IDisposable
{
    /// <summary>
    /// Registers a chord. A process ID limits callback delivery to that process's foreground window.
    /// Dispose the returned registration on the same thread used to register it.
    /// </summary>
    IDisposable Register(HotkeyChord chord, Action callback, int? foregroundProcessId = null);
}
