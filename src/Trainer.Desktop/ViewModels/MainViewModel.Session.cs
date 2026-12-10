using System.Diagnostics;
using System.Windows.Threading;
using Trainer.Core.Cheats;
using Trainer.Core.Models;
using Trainer.Core.Profiles;
using Trainer.Core.Sessions;
using Trainer.Games.Profiles;
using Trainer.Windows.Memory;

namespace Trainer.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private void Poll(object? sender, EventArgs args)
    {
        _log.DrainTo(Diagnostics);
        if (_closing || Busy || !_poll.IsCompleted)
            return;

        RefreshRows();
        _poll = PollAsync();
    }

    private async Task PollAsync()
    {
        try
        {
            await RefreshProcessesAsync();
        }
        catch (Exception error)
        {
            Report(error);
        }
    }

    private async Task RefreshProcessesAsync()
    {
        if (SelectedProfile is not { } profile || _game is not null)
            return;

        var observed = await Task.Run(() => _catalog.FindByExecutable(profile.Profile.ExecutableName));
        if (_closing || SelectedProfile != profile || _game is not null)
            return;

        ProcessStatus = observed.Count switch
        {
            0 => $"Waiting for {profile.Profile.ExecutableName}",
            1 => $"{profile.Profile.ExecutableName} is running",
            _ => $"{observed.Count} matching processes"
        };

        if (ProcessChoices.SequenceEqual(observed))
            return;

        var previous = SelectedProcess;
        ProcessChoices.Clear();
        foreach (var process in observed)
            ProcessChoices.Add(process);

        SelectedProcess = observed.FirstOrDefault(candidate => candidate == previous) ??
            (observed.Count == 1 ? observed[0] : null);
    }

    private async Task AttachAsync()
    {
        if (SelectedProfile is not { Profile: var profile } || SelectedProcess is not { } candidate)
            return;

        SessionStatus = "Attaching…";
        CompatibilityStatus = "Checking the executable and memory layout…";
        AttachedGame game;
        try
        {
            game = await Task.Run(() => OpenGameAsync(profile, candidate));
        }
        catch
        {
            SessionStatus = "Disconnected";
            CompatibilityStatus = "Attachment checks failed. See feedback or Diagnostics.";
            throw;
        }

        if (_closing || !game.Session.IsActive)
        {
            await game.DisposeAsync();
            SessionStatus = "Disconnected";
            CompatibilityStatus = "The process closed before attachment completed.";
            return;
        }

        _game = game;
        _exitRegistration = game.Session.Ended.Register(() =>
            _dispatcher.BeginInvoke(() => OnProcessExit(game), DispatcherPriority.Send));
        ProcessStatus = $"{candidate.ExecutableName} · PID {candidate.Id}";
        SessionStatus = "Attached";
        CompatibilityStatus = $"{game.Version} · layout validated";
        Feedback = $"Attached to {profile.Name}.";
        RegisterGameHotkeys();
        NotifyCommands();
    }

    private async Task<AttachedGame> OpenGameAsync(GameProfile profile, ProcessCandidate candidate)
    {
        var session = new ProcessSession(_catalog.Connect(candidate), _log);
        try
        {
            var version = FileVersionInfo.GetVersionInfo(candidate.ExecutablePath).FileVersion;
            if (version is null || !profile.Compatibility.FileVersions.Contains(version, StringComparer.Ordinal))
                throw new TrainerException($"Executable version {version ?? "unavailable"} is outside this profile's compatible builds.");

            var memory = new WindowsMemoryService(session, _log);
            var definitions = ProfileCheats.Create(profile, candidate, memory);
            return new(session, new CheatEngine(session, memory, _log), definitions, version);
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }

    private void OnProcessExit(AttachedGame game)
    {
        if (_closing || _game != game)
            return;

        _hotkeys.ClearGame();
        _ = FinishExitedSessionAsync(game);
    }

    private async Task FinishExitedSessionAsync(AttachedGame game)
    {
        await _operation;
        if (_game == game && !_closing)
            await RunBusyAsync(() => DetachAsync("Process exited"));
    }

    private async Task DetachAsync(string message)
    {
        var game = _game;
        _game = null;
        _exitRegistration.Dispose();
        _hotkeys.ClearGame();
        if (game is not null)
            await game.DisposeAsync();

        foreach (var row in Cheats)
            row.ApplyState(new(CheatState.Inactive), "");
        SessionStatus = message;
        CompatibilityStatus = "Select a process to check compatibility.";
        NotifyCommands();
        if (!_closing)
            await RefreshProcessesAsync();
    }

    private void RefreshRows()
    {
        if (_game is not { } game)
            return;

        foreach (var row in Cheats)
            row.ApplyState(game.Engine.GetStatus(row.Profile.Id));
    }

    private async Task DisableAllAsync()
    {
        if (_game is not { } game)
            return;

        await game.Engine.DisableAllAsync();
        if (_game != game || _closing)
            return;

        foreach (var row in Cheats)
            row.ApplyState(game.Engine.GetStatus(row.Profile.Id), row.IsActive ? "Cheat disabled." : null);
        Feedback = "All persistent cheats disabled.";
    }

    private sealed record AttachedGame(ProcessSession Session, CheatEngine Engine,
        IReadOnlyDictionary<string, CheatDefinition> Definitions, string Version) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                await Engine.DisposeAsync();
            }
            finally
            {
                await Session.DisposeAsync();
            }
        }
    }
}
