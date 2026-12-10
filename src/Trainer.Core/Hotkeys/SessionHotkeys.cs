namespace Trainer.Core.Hotkeys;

public sealed class SessionHotkeys(IHotkeyService service) : IDisposable
{
    private readonly Dictionary<string, Registration> _cheats = new(StringComparer.Ordinal);
    private Registration? _emergency;
    private int _gameRevision;
    private bool _disposed;

    // Call from the registration owner thread. The current shortcut remains live until persistence succeeds.
    public Task SetEmergencyAsync(HotkeyChord chord, Action disableAll, Func<Task>? persist = null) =>
        ChangeAsync(_emergency, chord, null, disableAll, persist, replacement => _emergency = replacement);

    public Task SetCheatAsync(string id, HotkeyChord? chord, int processId, Action activate, Func<Task>? persist = null)
    {
        _cheats.TryGetValue(id, out var current);
        var revision = _gameRevision;
        return ChangeAsync(current, chord, processId, activate, persist, replacement =>
        {
            if (replacement is null)
                _cheats.Remove(id);
            else
                _cheats[id] = replacement;
        }, () => revision == _gameRevision);
    }

    private async Task ChangeAsync(Registration? current, HotkeyChord? chord, int? processId,
        Action activate, Func<Task>? persist, Action<Registration?> apply, Func<bool>? scopeIsCurrent = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (current?.Chord == chord && current?.ProcessId == processId)
        {
            if (persist is not null)
                await persist();

            return;
        }

        var armed = false;
        Registration? pending = null;
        if (chord is { } value)
        {
            var handle = service.Register(value, () =>
            {
                if (armed)
                    activate();
            }, processId);
            pending = new Registration(value, processId, handle);
        }

        try
        {
            if (persist is not null)
                await persist();

            if (_disposed || scopeIsCurrent?.Invoke() == false)
                return;

            current?.Handle.Dispose();
            apply(pending);
            armed = true;
            pending = null;
        }
        finally
        {
            pending?.Handle.Dispose();
        }
    }

    public void ClearGame()
    {
        _gameRevision++;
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
