using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Trainer.Core.Abstractions;
using Trainer.Core.Cheats;
using Trainer.Core.Hotkeys;
using Trainer.Core.Models;
using Trainer.Core.Profiles;
using Trainer.Core.Settings;
using Trainer.Desktop.Services;
using Trainer.Games.Profiles;
using Trainer.Windows.Processes;

namespace Trainer.Desktop.ViewModels;

internal sealed partial class MainViewModel : Observable, IAsyncDisposable
{
    private readonly ObservableCollection<LoadedProfile> _library = [];
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _timer;
    private readonly DiagnosticBuffer _log;
    private readonly IProcessCatalog _catalog;
    private readonly SessionHotkeys _hotkeys;
    private readonly CancellationTokenSource _shutdown = new();
    private readonly PreferencesStore _settings = new(Path.Combine(TrainerPreferences.LocalDirectory, "settings.json"));
    private CancellationTokenSource _cheatRequests = new();
    private readonly HashSet<Task> _pendingCheats = [];
    private TrainerPreferences _preferences = new();

    private LoadedProfile? _selectedProfile;
    private ProcessCandidate? _selectedProcess;
    private AttachedGame? _game;
    private CancellationTokenRegistration _exitRegistration;
    private Task _operation = Task.CompletedTask;
    private Task _poll = Task.CompletedTask;
    private bool _closing;
    private bool _busy;
    private bool _disablingAll;
    private string _searchText = "";
    private string _libraryStatus = "Loading profiles…";
    private string _processStatus = "Select a profile.";
    private string _sessionStatus = "Disconnected";
    private string _compatibilityStatus = "Select a process to check compatibility.";
    private string _feedback = "";

    public MainViewModel(Dispatcher dispatcher, IHotkeyService hotkeyService, DiagnosticBuffer log)
    {
        _dispatcher = dispatcher;
        _log = log;
        _catalog = new WindowsProcessCatalog(log);
        _hotkeys = new SessionHotkeys(hotkeyService);
        LibraryView = CollectionViewSource.GetDefaultView(_library);
        LibraryView.Filter = MatchesSearch;

        AttachCommand = Command(() => RunBusyAsync(AttachAsync),
            () => CanChangeProfile && SelectedProfile is not null && SelectedProcess is not null);
        CheckGameUpdateCommand = Command(() => RunBusyAsync(CheckGameUpdateAsync),
            () => CanChangeProfile && SelectedProfile is not null && SelectedProcess is not null);
        DetachCommand = Command(() => RunBusyAsync(() => DetachAsync("Disconnected")), () => !Busy && _game is not null);
        ReloadCommand = Command(() => RunBusyAsync(() => LoadLibraryAsync()), () => CanChangeProfile);
        ImportCommand = Command(() => RunBusyAsync(ImportProfileAsync), () => CanChangeProfile);
        ImportCheatTableCommand = Command(() => RunBusyAsync(ImportCheatTableAsync), () => CanChangeProfile);
        NewProfileCommand = Command(() => RunBusyAsync(() => EditProfileAsync(null)), () => CanChangeProfile);
        EditProfileCommand = Command(() => RunBusyAsync(() => EditProfileAsync(SelectedProfile)),
            () => CanChangeProfile && SelectedProfile is not null);
        ExportCommand = Command(() => RunBusyAsync(ExportProfileAsync), () => !Busy && SelectedProfile is not null);
        PreviewAllCommand = Command(PreviewAllAsync, () => CanExecuteCheats && Cheats.Any(row => !row.IsActive));
        DisableAllCommand = Command(DisableAllAsync, () => _game is not null);
        ChooseProfileDirectoryCommand = Command(ChooseProfileDirectoryAsync, () => CanChangeProfile);
        SaveSettingsCommand = Command(() => RunBusyAsync(SaveSettingsAsync), () => !Busy);

        CopyPreferencesToForm();
        _timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _timer.Tick += Poll;
    }

    public ICollectionView LibraryView { get; }
    public ObservableCollection<ProcessCandidate> ProcessChoices { get; } = [];
    public ObservableCollection<CheatRow> Cheats { get; } = [];
    public ObservableCollection<string> Diagnostics { get; } = [];
    public ObservableCollection<string> ProfileErrors { get; } = [];

    public ICommand AttachCommand { get; }
    public ICommand CheckGameUpdateCommand { get; }
    public ICommand DetachCommand { get; }
    public ICommand ReloadCommand { get; }
    public ICommand ImportCommand { get; }
    public ICommand ImportCheatTableCommand { get; }
    public ICommand NewProfileCommand { get; }
    public ICommand EditProfileCommand { get; }
    public ICommand ExportCommand { get; }
    public ICommand PreviewAllCommand { get; }
    public ICommand DisableAllCommand { get; }
    public ICommand ChooseProfileDirectoryCommand { get; }
    public ICommand SaveSettingsCommand { get; }

    public bool Busy
    {
        get => _busy;
        private set
        {
            if (Set(ref _busy, value))
                NotifyCommands();
        }
    }

    public bool CanChangeProfile => !Busy && !_closing && _game is null;
    public bool CanExecuteCheats => !Busy && !_closing && !_disablingAll && _game is { Session.IsActive: true };
    public bool CanEditHotkeys => !Busy && !_closing && SelectedProfile is not null;
    public bool HasProfile => SelectedProfile is not null;
    public bool ShouldMinimizeToTray => _preferences.MinimizeToTray;
    public event Action<string>? NotificationRequested;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (Set(ref _searchText, value))
                LibraryView.Refresh();
        }
    }

    public LoadedProfile? SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            if (CanChangeProfile)
                SelectProfile(value);
        }
    }

    public ProcessCandidate? SelectedProcess
    {
        get => _selectedProcess;
        set
        {
            if (Set(ref _selectedProcess, value))
            {
                if (_game is null)
                    CompatibilityStatus = value is null ? "Select a process to check compatibility." : "Checked on attach.";

                NotifyCommands();
            }
        }
    }

    public string ActiveProfileName => SelectedProfile?.Profile.Name ?? "Select a game";
    public string ProfileDescription => SelectedProfile?.Profile.Description ?? "";
    public string? ArtworkPath => SelectedProfile is { Profile.Artwork: { } image } current
        ? Path.Combine(Path.GetDirectoryName(current.SourcePath)!, image)
        : null;
    public string LibraryStatus { get => _libraryStatus; private set => Set(ref _libraryStatus, value); }
    public string ProcessStatus { get => _processStatus; private set => Set(ref _processStatus, value); }
    public string SessionStatus { get => _sessionStatus; private set => Set(ref _sessionStatus, value); }
    public string CompatibilityStatus { get => _compatibilityStatus; private set => Set(ref _compatibilityStatus, value); }
    public string Feedback { get => _feedback; private set => Set(ref _feedback, value); }

    public async Task StartAsync()
    {
        await RunBusyAsync(InitializeAsync);
        if (!_closing)
            _timer.Start();
    }

    private async Task InitializeAsync()
    {
        var result = await Task.Run(_settings.Load);
        if (_closing)
            return;

        _preferences = result.Settings;
        CopyPreferencesToForm();
        if (result.Error is { } error)
            Report(new TrainerException(error));

        try
        {
            await _hotkeys.SetEmergencyAsync(HotkeyChord.Parse(_preferences.EmergencyHotkey), RequestDisableAll);
        }
        catch (TrainerException conflict)
        {
            Report(conflict);
        }

        await LoadLibraryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_closing)
            return;

        _closing = true;
        _shutdown.Cancel();
        _timer.Stop();
        _timer.Tick -= Poll;
        NotifyCommands();
        try
        {
            await Task.WhenAll(DetachAsync("Disconnected"), _operation, _poll);
        }
        finally
        {
            _hotkeys.Dispose();
            _cheatRequests.Dispose();
            _shutdown.Dispose();
        }
    }

    public void Report(Exception error)
    {
        Feedback = error.Message;
        _log.Write(new(DiagnosticLevel.Error, "application.operation", error.Message));
        _log.DrainTo(Diagnostics);
    }

    public async Task ExecuteCheatAsync(CheatRow row)
    {
        if (!CanExecuteCheats || _game is not { } game || !Cheats.Contains(row))
            return;

        var active = game.Engine.GetStatus(row.Profile.Id).State == CheatState.Active;
        if (!active && !row.CanWrite)
            return;

        var value = CheatValue.Parse(row.Profile.ValueType, active ? row.Profile.Value : row.ValueText);
        var definition = ProfileCheats.RequirePreview(game.Definitions[row.Profile.Id], row.Preview);
        var requests = _cheatRequests.Token;
        var pending = Task.Run(() => game.Engine.ToggleAsync(definition, value, requests), requests);
        _pendingCheats.Add(pending);
        CheatActivationResult result;
        try
        {
            result = await pending;
        }
        catch (OperationCanceledException) when (requests.IsCancellationRequested)
        {
            row.ApplyState(game.Engine.GetStatus(row.Profile.Id), "");
            return;
        }
        finally
        {
            _pendingCheats.Remove(pending);
        }

        if (_game != game || _closing || requests.IsCancellationRequested)
            return;

        row.ApplyState(game.Engine.GetStatus(row.Profile.Id), result.Message);
        if (!result.Succeeded)
        {
            row.UpdatePreview(null);
            await _hotkeys.SetCheatAsync(row.Profile.Id, null, game.Session.Process.Id, () => { });
        }

        ShowFeedback($"{row.Name} · {result.Message}", notify: true);
        if (_preferences.SoundsEnabled && result.Succeeded)
            (result.IsActive || !row.IsToggle ? System.Media.SystemSounds.Asterisk : System.Media.SystemSounds.Beep).Play();
    }

    private AsyncCommand Command(Func<Task> action, Func<bool> allowed) =>
        new(action, Report, () => !_closing && allowed());

    private Task RunBusyAsync(Func<Task> action) => Busy || _closing ? Task.CompletedTask : (_operation = RunAsync(action));

    private async Task RunAsync(Func<Task> action)
    {
        Busy = true;
        try
        {
            // Publish the operation before an action can enter a native dialog's nested message loop.
            await Task.Yield();
            if (!_closing)
                await action();
        }
        catch (OperationCanceledException) when (_closing)
        {
            Feedback = "Closing…";
        }
        catch (Exception error)
        {
            Report(error);
        }
        finally
        {
            Busy = false;
        }
    }

    private void NotifyCommands()
    {
        Notify(nameof(CanChangeProfile));
        CommandManager.InvalidateRequerySuggested();
    }

    private async Task CancelPendingCheatsAsync()
    {
        using var previous = _cheatRequests;
        _cheatRequests = new CancellationTokenSource();
        previous.Cancel();
        // Each command observes its own result. Cleanup waits until none can register on the old token.
        await Task.WhenAll(_pendingCheats.ToArray()).ConfigureAwait(
            ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
    }

    private void ShowFeedback(string message, bool notify)
    {
        Feedback = message;
        if (notify && _preferences.NotificationsEnabled)
            NotificationRequested?.Invoke(message);
    }

    public void RequestDisableAll() => DisableAllCommand.Execute(null);
}
