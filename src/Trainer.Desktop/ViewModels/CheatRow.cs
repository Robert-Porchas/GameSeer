using System.Windows.Input;
using Trainer.Core.Cheats;
using Trainer.Core.Profiles;
using Trainer.Games.Profiles;

namespace Trainer.Desktop.ViewModels;

internal sealed class CheatRow : Observable
{
    private string _valueText;
    private string _hotkeyText;
    private string _status = "";
    private string? _hotkeyError;
    private CheatPreview? _preview;
    private string? _previewError;
    private bool _active;
    private bool _operationInFlight;

    public CheatRow(CheatProfile profile, string? hotkey, MainViewModel owner)
    {
        Profile = profile;
        _valueText = profile.Value;
        _hotkeyText = hotkey ?? "";
        ExecuteCommand = new AsyncCommand(() => RunMemoryOperationAsync(() => owner.ExecuteCheatAsync(this)), error =>
        {
            Notify(nameof(IsActive));
            Status = error.Message;
            owner.Report(error);
        },
            () => !_operationInFlight && (CanWrite || IsActive) && owner.CanExecuteCheats);
        PreviewCommand = new AsyncCommand(() => RunMemoryOperationAsync(() => owner.PreviewCheatAsync(this)), owner.Report,
            () => !_operationInFlight && !IsActive && owner.CanExecuteCheats);
        SaveHotkeyCommand = new AsyncCommand(() => owner.SaveHotkeyAsync(this), owner.Report,
            () => owner.CanEditHotkeys);
    }

    public CheatProfile Profile { get; }
    public string Name => Profile.Name;
    public string Description => Profile.Description;
    public string ValueType => Profile.ValueType.ToString();
    public bool IsToggle => Profile.Kind == CheatKind.Freeze;
    public string ActionLabel => IsToggle ? (IsActive ? "Disable" : "Enable") : "Apply";
    public bool IsActive => _active;
    public bool CanEditValue => !_active;
    public bool CanWrite => Profile.Verified is true && _preview is not null;
    public CheatPreview? Preview => _preview;
    public string VerificationStatus => Profile.Verified is true ? "Author verified" : "Unverified · preview only";
    public string PreviewText => _preview is { } preview
        ? $"Read {preview.Value} at 0x{preview.Address:X}"
        : _previewError ?? "Preview the current value before applying.";
    public ICommand PreviewCommand { get; }
    public ICommand ExecuteCommand { get; }
    public ICommand SaveHotkeyCommand { get; }

    public string ValueText { get => _valueText; set => Set(ref _valueText, value); }
    public string HotkeyText { get => _hotkeyText; set => Set(ref _hotkeyText, value); }
    public string Status { get => _status; private set => Set(ref _status, value); }

    private async Task RunMemoryOperationAsync(Func<Task> action)
    {
        _operationInFlight = true;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            await action();
        }
        finally
        {
            _operationInFlight = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public void UpdatePreview(CheatPreview? preview, string? error = null)
    {
        _preview = preview;
        _previewError = error;
        Notify(nameof(PreviewText));
        CommandManager.InvalidateRequerySuggested();
    }

    public void ApplyState(CheatStatus state, string? result = null)
    {
        if (Set(ref _active, state.State == CheatState.Active, nameof(IsActive)))
        {
            Notify(nameof(ActionLabel));
            Notify(nameof(CanEditValue));
            CommandManager.InvalidateRequerySuggested();
        }

        if (result is not null)
            Notify(nameof(IsActive));

        if (state.Error is not null || result is not null)
            Status = state.Error ?? result ?? "";
        else if (IsActive)
            Status = "Active";
        else if (Status == "Active")
            Status = _hotkeyError ?? "";

        if (_hotkeyError is not null && string.IsNullOrEmpty(Status))
            Status = _hotkeyError;
    }

    public void SetHotkeyError(string? error)
    {
        if (_hotkeyError == Status)
            Status = "";

        _hotkeyError = error;
        if (error is not null)
            Status = error;
    }
}
