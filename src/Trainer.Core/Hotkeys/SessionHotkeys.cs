namespace Trainer.Core.Hotkeys;

public sealed class SessionHotkeys(IHotkeyService service) : IDisposable
{
    private readonly Dictionary<string, Registration> _cheats = new(StringComparer.Ordinal);
    private Registration? _emergency;
    private bool _disposed;

    public void SetEmergency(HotkeyChord chord, Action disableAll)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_emergency?.Chord == chord)
            return;

        var replacement = service.Register(chord, disableAll);
        _emergency?.Handle.Dispose();
        _emergency = new(chord, null, replacement);
    }

    public void SetCheat(string id, HotkeyChord? chord, int processId, Action activate)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (chord is null)
        {
            if (_cheats.Remove(id, out var removed))
                removed.Handle.Dispose();

            return;
        }

        _cheats.TryGetValue(id, out var current);
        if (current?.Chord == chord && current.ProcessId == processId)
            return;

        var handle = service.Register(chord.Value, activate, processId);
        current?.Handle.Dispose();
        _cheats[id] = new(chord.Value, processId, handle);
    }

    public void ClearGame()
    {
        foreach (var registration in _cheats.Values)
            registration.Handle.Dispose();

        _cheats.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        try
        {
            ClearGame();
            _emergency?.Handle.Dispose();
        }
        finally
        {
            service.Dispose();
        }
    }

    private sealed record Registration(HotkeyChord Chord, int? ProcessId, IDisposable Handle);
}
