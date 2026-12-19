using System.Globalization;
using System.Windows;
using Trainer.Core.Models;
using Trainer.Core.Profiles;
using Trainer.Core.Sessions;
using Trainer.Desktop.Views;
using Trainer.Games.Profiles;
using Trainer.Windows.Memory;

namespace Trainer.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private async Task CheckGameUpdateAsync()
    {
        if (_game is not null || SelectedProfile is not { Profile: var profile } || SelectedProcess is not { } candidate)
            return;

        var shutdown = _shutdown.Token;
        var report = await Task.Run(() => ReadGameUpdateAsync(profile, candidate, shutdown), shutdown);
        if (_closing)
            return;

        var dialog = new GameUpdateWindow(profile.Name, candidate, report) { Owner = Application.Current.MainWindow };
        using (shutdown.Register(() => _dispatcher.BeginInvoke(dialog.RequestClose)))
        {
            if (dialog.ShowDialog() != true || _closing)
                return;
        }

        var draftId = SuggestUpdateDraftId(profile.Id);
        var draft = GameUpdateCheck.CreateDraft(profile, report.Identity, draftId);
        await ShowNewProfileEditorAsync(draft, draftId,
            "Review the copied addresses and layout guard against the updated game. Every cheat starts unverified.");
    }

    private async Task<GameUpdateReport> ReadGameUpdateAsync(GameProfile profile, ProcessCandidate candidate,
        CancellationToken shutdown)
    {
        shutdown.ThrowIfCancellationRequested();
        await using var session = new ProcessSession(_catalog.Connect(candidate), _log);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(shutdown, session.Ended);
        try
        {
            var memory = new WindowsMemoryService(session, _log);
            return await GameUpdateCheck.InspectAsync(profile, session.Process, memory, stop.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!shutdown.IsCancellationRequested && session.Ended.IsCancellationRequested)
        {
            throw new TrainerException("The selected process exited during the update check. Select a running process and try again.");
        }
    }

    private string SuggestUpdateDraftId(string originalId)
    {
        const int maxIdLength = 64;
        var ids = _library.Select(item => item.Profile.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var attempt = 1; ; attempt++)
        {
            var suffix = attempt == 1 ? "-update" : "-update-" + attempt.ToString(CultureInfo.InvariantCulture);
            var prefix = originalId[..Math.Min(originalId.Length, maxIdLength - suffix.Length)].TrimEnd('-');
            var id = prefix + suffix;
            if (!ids.Contains(id))
                return id;
        }
    }
}
