using System.IO;
using System.Windows;
using Microsoft.Win32;
using Trainer.Core.Profiles;
using Trainer.Desktop.Views;

namespace Trainer.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    public string ProfileEditorLabel =>
        SelectedProfile is { } profile && Store().IsEditable(profile) ? "Edit profile" : "Copy profile";

    private ProfileStore Store() => new(Path.Combine(AppContext.BaseDirectory, "profiles"), _preferences.ProfileDirectory);

    private bool MatchesSearch(object item) => item is LoadedProfile { Profile: var profile } &&
        (profile.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
         profile.ExecutableName.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
         profile.Description.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

    private void SelectProfile(LoadedProfile? profile)
    {
        if (!Set(ref _selectedProfile, profile, nameof(SelectedProfile)))
            return;

        ProcessChoices.Clear();
        SelectedProcess = null;
        CompatibilityStatus = "Select a process to check compatibility.";
        ProcessStatus = profile is null ? "Select a profile." : "Looking for the game…";

        Cheats.Clear();
        if (profile is not null)
        {
            foreach (var cheat in profile.Profile.Cheats)
                Cheats.Add(new CheatRow(cheat, EffectiveHotkey(profile.Profile, cheat), this));
        }

        Notify(nameof(HasProfile));
        Notify(nameof(ActiveProfileName));
        Notify(nameof(ProfileDescription));
        Notify(nameof(ArtworkPath));
        Notify(nameof(ProfileEditorLabel));
        NotifyCommands();
    }

    private async Task LoadLibraryAsync(string? selectId = null)
    {
        var store = Store();
        var result = await Task.Run(store.Load);
        if (_closing)
            return;

        if (selectId is not null)
            SearchText = "";

        var currentId = selectId ?? SelectedProfile?.Profile.Id;
        _library.Clear();
        foreach (var profile in result.Profiles)
            _library.Add(profile);

        ProfileErrors.Clear();
        foreach (var error in result.Errors)
            ProfileErrors.Add($"{Path.GetFileName(error.Path)} · {error.Message}");

        LibraryStatus = _library.Count == 0 ? "No profiles found." :
            $"{_library.Count} {(_library.Count == 1 ? "profile" : "profiles")}";
        var visible = LibraryView.Cast<LoadedProfile>();
        SelectProfile(visible.FirstOrDefault(item => item.Profile.Id == currentId) ?? visible.FirstOrDefault());
        await RefreshProcessesAsync();
    }

    private Task EditProfileAsync(LoadedProfile? original)
    {
        var store = Store();
        var canEdit = original is not null && store.IsEditable(original);
        var model = new ProfileEditorViewModel(original?.Profile, canEdit,
            profile => canEdit ? store.Update(original!, profile) : store.Create(profile), _shutdown.Token);
        return ShowProfileEditorAsync(model);
    }

    private Task ShowNewProfileEditorAsync(GameProfile seed, string? initialId = null, string? message = null) =>
        ShowProfileEditorAsync(new ProfileEditorViewModel(seed, false, Store().Create, _shutdown.Token, initialId, message));

    private async Task ShowProfileEditorAsync(ProfileEditorViewModel model)
    {
        if (_closing)
            return;

        var editor = new ProfileEditorWindow(model) { Owner = Application.Current.MainWindow };
        using var closeOnShutdown = _shutdown.Token.Register(() => _dispatcher.BeginInvoke(editor.RequestClose));
        if (editor.ShowDialog() != true || editor.Result is not { } saved || _closing)
            return;

        await LoadLibraryAsync(saved.Profile.Id);
        Feedback = $"Saved {saved.Profile.Name}.";
    }

    private async Task ImportProfileAsync()
    {
        var dialog = new OpenFileDialog { Filter = "Game profiles (*.json)|*.json", Title = "Import game profile" };
        if (dialog.ShowDialog() != true)
            return;

        var store = Store();
        var result = await Task.Run(() => store.Import(dialog.FileName));
        await LoadLibraryAsync(result.Profile.Id);
        Feedback = $"Imported {result.Profile.Name}.";
    }

    private async Task ImportCheatTableAsync()
    {
        var dialog = new OpenFileDialog { Filter = "Cheat Engine tables (*.ct)|*.ct", Title = "Import Cheat Engine table" };
        if (dialog.ShowDialog(Application.Current.MainWindow) != true || _closing)
            return;

        var result = await Task.Run(() => CheatEngineTableImporter.Read(dialog.FileName, _shutdown.Token), _shutdown.Token);
        if (_closing)
            return;

        const int displayedReasons = 6;
        var reasons = string.Join(Environment.NewLine, result.Skipped.Take(displayedReasons));
        if (result.Skipped.Count > displayedReasons)
            reasons += $"{Environment.NewLine}Additional skip reasons: {result.Skipped.Count - displayedReasons}.";

        if (result.Cheats.Count == 0)
        {
            Feedback = result.Skipped.Count == 0 ? "This table contains no supported cheat entries." :
                $"This table contains no supported cheat entries.{Environment.NewLine}{reasons}";
            return;
        }

        var executables = result.Cheats.Select(cheat => cheat.Address.Module).OfType<string>()
            .Where(module => module.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToArray();
        var fileName = Path.GetFileNameWithoutExtension(dialog.FileName);
        var name = fileName.Length <= 128 ? fileName : fileName[..(char.IsHighSurrogate(fileName[127]) ? 127 : 128)];
        var seed = new GameProfile(1, "", name, "", executables.Length == 1 ? executables[0] : "",
            new CompatibilityProfile([]), result.Cheats);
        var notes = $"Imported {result.Cheats.Count} unverified entries. Set the executable build, layout guard, and action values before saving.";
        if (result.Skipped.Count > 0)
            notes += $"{Environment.NewLine}Skipped entries and reasons{Environment.NewLine}{reasons}";

        await ShowNewProfileEditorAsync(seed, message: notes);
    }

    private async Task ExportProfileAsync()
    {
        if (SelectedProfile is not { Profile: var profile })
            return;

        var dialog = new SaveFileDialog
        {
            Filter = "Game profiles (*.json)|*.json",
            FileName = $"{profile.Id}.json",
            Title = "Export game profile"
        };
        if (dialog.ShowDialog() != true)
            return;

        var store = Store();
        await Task.Run(() => store.Export(profile, dialog.FileName));
        Feedback = $"Exported {profile.Name}.";
    }
}
