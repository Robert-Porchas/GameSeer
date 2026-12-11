using Trainer.Core.Hotkeys;
using Trainer.Core.Models;

namespace Trainer.Core.Tests;

public sealed class SessionHotkeysTests
{
    [Fact]
    public async Task ConflictPreservesPreviousBindingAndClearKeepsEmergency()
    {
        var service = new RecordingService();
        using var registrations = new SessionHotkeys(service);
        var emergency = HotkeyChord.Parse("Ctrl+Shift+F11");
        var original = HotkeyChord.Parse("Ctrl+F1");
        var updated = HotkeyChord.Parse("Ctrl+F2");
        await registrations.SetEmergencyAsync(emergency, () => { });
        await registrations.SetCheatAsync("health", original, 42, () => { });

        await Assert.ThrowsAsync<TrainerException>(() => registrations.SetCheatAsync("health", emergency, 42, () => { }));
        Assert.Equal(42, service.Registrations[original]);

        await registrations.SetCheatAsync("health", updated, 42, () => { });
        Assert.False(service.Registrations.ContainsKey(original));
        Assert.Equal(42, service.Registrations[updated]);

        registrations.ClearGame();
        Assert.Null(Assert.Single(service.Registrations).Value);
        registrations.Dispose();
        Assert.Empty(service.Registrations);
    }

    [Fact]
    public async Task FailedSaveKeepsThePreviousRegistration()
    {
        var service = new RecordingService();
        using var registrations = new SessionHotkeys(service);
        var previous = HotkeyChord.Parse("Ctrl+F1");
        var replacement = HotkeyChord.Parse("Ctrl+F2");
        await registrations.SetCheatAsync("health", previous, 42, () => { });

        await Assert.ThrowsAsync<IOException>(() => registrations.SetCheatAsync("health", replacement, 42,
            () => { }, () =>
            {
                Assert.True(service.Registrations.ContainsKey(previous));
                Assert.True(service.Registrations.ContainsKey(replacement));
                return Task.FromException(new IOException("Cannot save settings."));
            }));

        Assert.Equal(previous, Assert.Single(service.Registrations).Key);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ClearingTheGameReleasesCurrentAndPendingLeasesBeforeTheSaveCompletes(bool saveFails)
    {
        var service = new RecordingService();
        using var registrations = new SessionHotkeys(service);
        var emergency = HotkeyChord.Parse("Ctrl+Shift+F11");
        var previous = HotkeyChord.Parse("Ctrl+F1");
        var replacement = HotkeyChord.Parse("Ctrl+F2");
        await registrations.SetEmergencyAsync(emergency, () => { });
        await registrations.SetCheatAsync("health", previous, 42, () => { });

        var saving = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = registrations.SetCheatAsync("health", replacement, 42, () => { }, () => saving.Task);
        registrations.ClearGame();
        Assert.Equal(emergency, Assert.Single(service.Registrations).Key);

        var savingAgain = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pendingAgain = registrations.SetCheatAsync("health", replacement, 42, () => { }, () => savingAgain.Task);
        if (saveFails)
        {
            saving.SetException(new IOException("Cannot save settings."));
            await Assert.ThrowsAsync<IOException>(() => pending);
        }
        else
        {
            saving.SetResult();
            await pending;
        }

        Assert.Equal(42, service.Registrations[replacement]);
        savingAgain.SetResult();
        await pendingAgain;
        Assert.Equal(42, service.Registrations[replacement]);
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
