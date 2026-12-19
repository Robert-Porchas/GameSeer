using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using Microsoft.Win32;
using Trainer.Core.Cheats;
using Trainer.Core.Models;
using Trainer.Core.Profiles;
using Trainer.Games.Fixture;
using Trainer.Games.Profiles;

namespace Trainer.Desktop.ViewModels;

internal sealed class ProfileEditorViewModel : Observable
{
    private readonly Func<GameProfile, LoadedProfile> _persist;
    private readonly CancellationToken _shutdown;
    private CheatDraft? _selectedCheat;
    private string _executableName;
    private string _fileVersions;
    private string _fingerprints;
    private string _guardModule;
    private string _guardOffset;
    private string _guardOffsets;
    private string _guardExpected;
    private bool _busy;
    private string _feedback = "";

    public ProfileEditorViewModel(GameProfile? original, bool editExisting, Func<GameProfile, LoadedProfile> persist,
        CancellationToken shutdown, string? initialId = null, string? draftNotes = null)
    {
        _persist = persist;
        _shutdown = shutdown;
        Title = editExisting ? "Edit profile" : original is { Id.Length: > 0 } ? "Copy profile" : "New profile";
        CanEditId = !editExisting;
        Id = editExisting ? original!.Id : initialId ??
            (original is { Id.Length: > 0 } ? $"{original.Id[..Math.Min(original.Id.Length, 59)].TrimEnd('-')}-copy" : "");
        DraftNotes = draftNotes ?? "";
        Name = original?.Name ?? "";
        Description = original?.Description ?? "";
        Artwork = original?.Artwork ?? "";
        _executableName = original?.ExecutableName ?? "";
        _fileVersions = original is null ? "" : string.Join(Environment.NewLine, original.Compatibility.FileVersions);
        _fingerprints = string.Join(Environment.NewLine, original?.Compatibility.Sha256 ?? []);
        var guard = original?.Compatibility.LayoutGuard;
        _guardModule = guard?.Address.Module ?? "";
        _guardOffset = guard?.Address.RootOffset?.ToString(CultureInfo.InvariantCulture) ?? "";
        _guardOffsets = CheatDraft.OffsetText(guard?.Address.Offsets ?? []);
        _guardExpected = guard?.Expected.ToString(CultureInfo.InvariantCulture) ?? "";

        foreach (var cheat in original?.Cheats ?? [])
            Cheats.Add(new CheatDraft(cheat.Id, cheat, editExisting));

        if (Cheats.Count == 0)
            AddCheat();

        SelectedCheat = Cheats[0];
        SaveCommand = new AsyncCommand(SaveAsync, Report, () => !IsBusy);
        BrowseExecutableCommand = new AsyncCommand(BrowseExecutableAsync, Report, () => !IsBusy);
        AddCheatCommand = new AsyncCommand(() => { AddCheat(); return Task.CompletedTask; }, Report,
            () => !IsBusy && Cheats.Count < 128);
        RemoveCheatCommand = new AsyncCommand(RemoveCheatAsync, Report, () => !IsBusy && SelectedCheat is not null);
    }

    public string Title { get; }
    public string DraftNotes { get; }
    public bool CanEditId { get; }
    public string Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Artwork { get; set; }
    public string ExecutableName { get => _executableName; set => ChangeTarget(ref _executableName, value); }
    public string FileVersions { get => _fileVersions; set => ChangeTarget(ref _fileVersions, value); }
    public string Fingerprints { get => _fingerprints; set => ChangeTarget(ref _fingerprints, value); }
    public string GuardModule { get => _guardModule; set => ChangeTarget(ref _guardModule, value); }
    public string GuardOffset { get => _guardOffset; set => ChangeTarget(ref _guardOffset, value); }
    public string GuardOffsets { get => _guardOffsets; set => ChangeTarget(ref _guardOffsets, value); }
    public string GuardExpected { get => _guardExpected; set => ChangeTarget(ref _guardExpected, value); }
    public bool IsBusy { get => _busy; private set => Set(ref _busy, value); }
    public string Feedback { get => _feedback; private set => Set(ref _feedback, value); }
    public ObservableCollection<CheatDraft> Cheats { get; } = [];
    public IReadOnlyList<CheatKind> Kinds { get; } = Enum.GetValues<CheatKind>();
    public IReadOnlyList<MemoryValueType> ValueTypes { get; } = Enum.GetValues<MemoryValueType>();
    public CheatDraft? SelectedCheat
    {
        get => _selectedCheat;
        set
        {
            if (Set(ref _selectedCheat, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    public ICommand SaveCommand { get; }
    public ICommand BrowseExecutableCommand { get; }
    public ICommand AddCheatCommand { get; }
    public ICommand RemoveCheatCommand { get; }
    public event Action<LoadedProfile>? Saved;

    private void ChangeTarget(ref string storage, string value,
        [System.Runtime.CompilerServices.CallerMemberName] string? property = null)
    {
        if (!Set(ref storage, value, property))
            return;

        foreach (var cheat in Cheats)
            cheat.Verified = false;
    }

    private void AddCheat()
    {
        var index = 1;
        while (Cheats.Any(cheat => cheat.Id == $"cheat-{index}"))
            index++;

        var draft = new CheatDraft($"cheat-{index}");
        Cheats.Add(draft);
        SelectedCheat = draft;
    }

    private Task RemoveCheatAsync()
    {
        if (SelectedCheat is { } cheat)
        {
            Cheats.Remove(cheat);
            SelectedCheat = Cheats.FirstOrDefault();
        }

        return Task.CompletedTask;
    }

    private async Task BrowseExecutableAsync()
    {
        var dialog = new OpenFileDialog { Title = "Select the target executable", Filter = "Windows executables (*.exe)|*.exe" };
        if (dialog.ShowDialog() != true)
            return;

        IsBusy = true;
        try
        {
            var identity = await Task.Run(() => ExecutableCompatibility.InspectAsync(dialog.FileName, _shutdown), _shutdown);
            ExecutableName = Path.GetFileName(dialog.FileName);
            FileVersions = identity.FileVersion;
            Fingerprints = identity.Sha256 ?? "";
            Feedback = "Captured this executable's file version and SHA-256 fingerprint.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SaveAsync()
    {
        IsBusy = true;
        try
        {
            var profile = BuildProfile();
            var saved = await Task.Run(() => _persist(profile), _shutdown);
            IsBusy = false;
            Saved?.Invoke(saved);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private GameProfile BuildProfile()
    {
        var cheats = Cheats.Select(cheat => cheat.ToProfile()).ToArray();
        if (cheats.Length == 0)
            throw new TrainerException("Add at least one cheat to the profile.");

        var hasGuard = cheats.Any(cheat => cheat.Address.Provider is null) ||
            new[] { GuardModule, GuardOffset, GuardOffsets, GuardExpected }.Any(field => !string.IsNullOrWhiteSpace(field));
        var guard = hasGuard ? new LayoutGuard(ProfileAddressText.ModulePath(GuardModule, GuardOffset, GuardOffsets, "layout guard"),
            ProfileAddressText.UnsignedNumber(GuardExpected, "expected guard value")) : null;
        var fingerprints = Lines(Fingerprints);
        var compatibility = new CompatibilityProfile(Lines(FileVersions), fingerprints.Length > 0 ? fingerprints : null, guard);
        var profile = new GameProfile(1, Id.Trim(), Name.Trim(), Description.Trim(),
            ExecutableName.Trim(), compatibility, cheats, string.IsNullOrWhiteSpace(Artwork) ? null : Artwork.Trim());

        foreach (var cheat in cheats.Where(cheat => cheat.Address.Provider == "fixture"))
            ControlledFixture.ValidateField(cheat.Address.Offsets, cheat.ValueType);

        return profile;
    }

    private static string[] Lines(string value) => value.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private void Report(Exception error) => Feedback = error.Message;
}
