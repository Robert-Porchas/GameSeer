using Trainer.Core.Hotkeys;
using Trainer.Core.Models;

namespace Trainer.Core.Tests;

public sealed class SessionHotkeysTests
{
    [Fact]
    public void ConflictPreservesPreviousBindingAndClearKeepsEmergency()
    {
        var service = new RecordingService();
        using var registrations = new SessionHotkeys(service);
        var emergency = HotkeyChord.Parse("Ctrl+Shift+F11");
        var original = HotkeyChord.Parse("Ctrl+F1");
        var updated = HotkeyChord.Parse("Ctrl+F2");
        registrations.SetEmergency(emergency, () => { });
        registrations.SetCheat("health", original, 42, () => { });

        Assert.Throws<TrainerException>(() => registrations.SetCheat("health", emergency, 42, () => { }));
        Assert.Equal(42, service.Registrations[original]);

        registrations.SetCheat("health", updated, 42, () => { });
        Assert.False(service.Registrations.ContainsKey(original));
        Assert.Equal(42, service.Registrations[updated]);

        registrations.ClearGame();
        Assert.Null(Assert.Single(service.Registrations).Value);
        registrations.Dispose();
        Assert.Empty(service.Registrations);
    }

    private sealed class RecordingService : IHotkeyService
    {
        public Dictionary<HotkeyChord, int?> Registrations { get; } = new();

        public IDisposable Register(HotkeyChord chord, Action callback, int? foregroundProcessId = null)
        {
            if (!Registrations.TryAdd(chord, foregroundProcessId))
                throw new TrainerException("Hotkey already registered.");

            return new Removal(Registrations, chord);
        }

        public void Dispose() => Registrations.Clear();

        private sealed record Removal(Dictionary<HotkeyChord, int?> Registrations, HotkeyChord Chord) : IDisposable
        {
            public void Dispose() => Registrations.Remove(Chord);
        }
    }
}
