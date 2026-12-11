using System.Globalization;
using Trainer.Core.Cheats;
using Trainer.Core.Models;
using Trainer.Core.Profiles;

namespace Trainer.Desktop.ViewModels;

internal sealed class CheatDraft : Observable
{
    private string _name;
    private CheatKind _kind;
    private MemoryValueType _valueType;
    private string _value;
    private string _interval;
    private bool _useFixture;
    private string _module;
    private string _rootOffset;
    private string _offsets;
    private bool _verified;

    public CheatDraft(string id, CheatProfile? cheat = null, bool preserveVerification = false)
    {
        Id = id;
        _name = cheat?.Name ?? "New cheat";
        Description = cheat?.Description ?? "";
        _kind = cheat?.Kind ?? CheatKind.Set;
        _valueType = cheat?.ValueType ?? MemoryValueType.Int32;
        _value = cheat?.Value ?? "";
        Hotkey = cheat?.Hotkey ?? "";
        _interval = cheat?.FreezeIntervalMs?.ToString(CultureInfo.InvariantCulture) ?? "";
        _useFixture = cheat?.Address.Provider == "fixture";
        _module = cheat?.Address.Module ?? "";
        _rootOffset = cheat?.Address.RootOffset?.ToString(CultureInfo.InvariantCulture) ?? "";
        _offsets = cheat is null ? "" : OffsetText(cheat.Address.Offsets);
        _verified = preserveVerification && cheat?.Verified is true;
    }

    public string Id { get; set; }
    public string Name { get => _name; set => Set(ref _name, value); }
    public string Description { get; set; }
    public string Hotkey { get; set; }

    public CheatKind Kind
    {
        get => _kind;
        set
        {
            ChangeDefinition(ref _kind, value);
            Notify(nameof(IsFreeze));
        }
    }

    public bool IsFreeze => Kind == CheatKind.Freeze;
    public MemoryValueType ValueType { get => _valueType; set => ChangeDefinition(ref _valueType, value); }
    public string Value { get => _value; set => ChangeDefinition(ref _value, value); }
    public string FreezeInterval { get => _interval; set => ChangeDefinition(ref _interval, value); }
    public bool UseFixture { get => _useFixture; set => ChangeDefinition(ref _useFixture, value); }
    public string Module { get => _module; set => ChangeDefinition(ref _module, value); }
    public string RootOffset { get => _rootOffset; set => ChangeDefinition(ref _rootOffset, value); }
    public string Offsets { get => _offsets; set => ChangeDefinition(ref _offsets, value); }
    public bool Verified { get => _verified; set => Set(ref _verified, value); }

    private void ChangeDefinition<T>(ref T storage, T value,
        [System.Runtime.CompilerServices.CallerMemberName] string? property = null)
    {
        if (Set(ref storage, value, property))
            Verified = false;
    }

    public CheatProfile ToProfile()
    {
        var field = $"cheat '{Id.Trim()}'";
        var address = UseFixture
            ? new AddressProfile(ProfileAddressText.Offsets(Offsets, field), Provider: "fixture")
            : ProfileAddressText.ModulePath(Module, RootOffset, Offsets, field);
        int? interval = null;
        if (IsFreeze && !string.IsNullOrWhiteSpace(FreezeInterval))
        {
            if (!int.TryParse(FreezeInterval.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds))
                throw new TrainerException($"Enter a whole number of milliseconds for {field}.");

            interval = milliseconds;
        }

        return new CheatProfile(Id.Trim(), Name.Trim(), Description.Trim(), Kind, ValueType, Value.Trim(), address,
            string.IsNullOrWhiteSpace(Hotkey) ? null : Hotkey.Trim(), interval, Verified);
    }

    public static string OffsetText(IReadOnlyList<long> offsets) =>
        string.Join(", ", offsets.Select(offset => offset.ToString(CultureInfo.InvariantCulture)));
}
