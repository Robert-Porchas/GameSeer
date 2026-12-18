using Trainer.Core.Abstractions;
using Trainer.Core.Cheats;
using Trainer.Core.Models;
using Trainer.Core.Profiles;

namespace Trainer.Games.Profiles;

public sealed record GameUpdateCheatResult(string Id, string Name, CheatPreview? Preview, string? Error);

public sealed record GameUpdateReport(
    ExecutableIdentity Identity,
    bool VersionMatches,
    bool? FingerprintMatches,
    string? GuardError,
    IReadOnlyList<GameUpdateCheatResult> Cheats)
{
    public bool BuildMatches => VersionMatches && FingerprintMatches != false;
}

public static class GameUpdateCheck
{
    public static async Task<GameUpdateReport> InspectAsync(GameProfile profile, ProcessCandidate process,
        IMemoryService memory, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(profile.ExecutableName, process.ExecutableName, StringComparison.OrdinalIgnoreCase))
            throw new TrainerException("The selected process does not match the profile executable.");

        var identity = await ExecutableCompatibility.InspectAsync(process.ExecutablePath, cancellationToken)
            .ConfigureAwait(false);
        var versionMatches = profile.Compatibility.FileVersions.Contains(identity.FileVersion, StringComparer.Ordinal);
        var fingerprints = profile.Compatibility.Sha256;
        bool? fingerprintMatches = fingerprints is null ? null :
            identity.Sha256 is { } sha256 && fingerprints.Contains(sha256, StringComparer.OrdinalIgnoreCase);
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyDictionary<string, CheatDefinition> definitions;
        try
        {
            definitions = ProfileCheats.Create(profile, process, memory);
        }
        catch (TrainerException error)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var skipped = profile.Cheats.Select(cheat => new GameUpdateCheatResult(cheat.Id, cheat.Name,
                null, "Skipped because the layout check failed.")).ToArray();
            return new(identity, versionMatches, fingerprintMatches, error.Message, skipped);
        }

        var results = new List<GameUpdateCheatResult>(profile.Cheats.Count);
        foreach (var cheat in profile.Cheats)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var preview = ProfileCheats.Preview(cheat, definitions[cheat.Id], memory);
                results.Add(new(cheat.Id, cheat.Name, preview, null));
            }
            catch (TrainerException error)
            {
                results.Add(new(cheat.Id, cheat.Name, null, error.Message));
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new(identity, versionMatches, fingerprintMatches, null, results.AsReadOnly());
    }

    public static GameProfile CreateDraft(GameProfile source, ExecutableIdentity identity, string draftId)
    {
        if (string.IsNullOrWhiteSpace(identity.FileVersion) || string.IsNullOrWhiteSpace(identity.Sha256))
            throw new TrainerException("An observed file version and SHA-256 are required for an update draft.");

        if (string.Equals(source.Id, draftId, StringComparison.OrdinalIgnoreCase))
            throw new TrainerException("Choose a new ID for the update draft.");

        return source with
        {
            Id = draftId,
            Compatibility = new([identity.FileVersion], [identity.Sha256], source.Compatibility.LayoutGuard),
            Cheats = source.Cheats.Select(cheat => cheat with { Verified = false }).ToArray()
        };
    }
}
