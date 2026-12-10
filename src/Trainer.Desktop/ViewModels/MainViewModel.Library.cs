using System.IO;
using Microsoft.Win32;
using Trainer.Core.Profiles;

namespace Trainer.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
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
