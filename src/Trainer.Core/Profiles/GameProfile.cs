using Trainer.Core.Cheats;

namespace Trainer.Core.Profiles;

public sealed record GameProfile(
    int SchemaVersion,
    string Id,
    string Name,
    string Description,
    string ExecutableName,
    CompatibilityProfile Compatibility,
    IReadOnlyList<CheatProfile> Cheats,
    string? Artwork = null);

public sealed record CompatibilityProfile(
    IReadOnlyList<string> FileVersions,
    IReadOnlyList<string>? Sha256 = null,
    LayoutGuard? LayoutGuard = null);

public sealed record LayoutGuard(AddressProfile Address, ulong Expected);

public enum CheatKind
{
    Set,
    Increment,
    Freeze
}

public sealed record CheatProfile(
    string Id,
    string Name,
    string Description,
    CheatKind Kind,
    MemoryValueType ValueType,
    string Value,
    AddressProfile Address,
    string? Hotkey = null,
    int? FreezeIntervalMs = null,
    bool? Verified = null);

public sealed record AddressProfile(
    IReadOnlyList<long> Offsets,
    string? Module = null,
    long? RootOffset = null,
    string? Provider = null);

public sealed record ProfileLibrary(IReadOnlyList<LoadedProfile> Profiles, IReadOnlyList<ProfileLoadError> Errors);

public sealed record LoadedProfile(GameProfile Profile, string SourcePath);

public sealed record ProfileLoadError(string Path, string Message);
