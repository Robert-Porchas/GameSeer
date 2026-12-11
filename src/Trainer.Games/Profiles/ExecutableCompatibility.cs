using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using Trainer.Core.Models;
using Trainer.Core.Profiles;

namespace Trainer.Games.Profiles;

public sealed record ExecutableIdentity(string FileVersion, string? Sha256);

public static class ExecutableCompatibility
{
    public static Task<ExecutableIdentity> VerifyAsync(string executablePath,
        CompatibilityProfile compatibility, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(compatibility);
        return ReadAsync(executablePath, compatibility, compatibility.Sha256 is not null, cancellationToken);
    }

    public static Task<ExecutableIdentity> InspectAsync(string executablePath, CancellationToken cancellationToken = default) =>
        ReadAsync(executablePath, null, includeFingerprint: true, cancellationToken);

    private static async Task<ExecutableIdentity> ReadAsync(string executablePath, CompatibilityProfile? compatibility,
        bool includeFingerprint, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        cancellationToken.ThrowIfCancellationRequested();

        var executableName = Path.GetFileName(executablePath);
        try
        {
            await using var executable = new FileStream(executablePath, FileMode.Open, FileAccess.Read,
                FileShare.Read, bufferSize: 64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var version = FileVersionInfo.GetVersionInfo(executablePath).FileVersion;
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(version))
                throw new TrainerException($"'{executableName}' has no readable file version. Choose a supported executable.");

            if (compatibility is not null && !compatibility.FileVersions.Contains(version, StringComparer.Ordinal))
            {
                var supported = string.Join(", ", compatibility.FileVersions);
                throw new TrainerException(
                    $"'{executableName}' file version '{version}' is incompatible. Supported versions are {supported}.");
            }

            if (!includeFingerprint)
                return new(version, null);

            var hash = await SHA256.HashDataAsync(executable, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            var fingerprint = Convert.ToHexString(hash);
            if (compatibility?.Sha256 is { } fingerprints &&
                !fingerprints.Contains(fingerprint, StringComparer.OrdinalIgnoreCase))
            {
                throw new TrainerException(
                    $"'{executableName}' has an incompatible SHA-256 fingerprint ({fingerprint}). Choose an approved build.");
            }

            return new(version, fingerprint);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception)
        {
            throw new TrainerException($"Could not read '{executableName}' to verify compatibility. {error.Message}", error);
        }
    }
}
