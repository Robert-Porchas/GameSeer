using System.Reflection;
using System.Security.Cryptography;
using Trainer.Core.Models;
using Trainer.Core.Profiles;
using Trainer.Games.Profiles;

namespace Trainer.Core.Tests;

public sealed class ExecutableCompatibilityTests
{
    private static readonly Assembly FixtureAssembly = typeof(ExecutableCompatibilityTests).Assembly;
    private static string ImagePath => FixtureAssembly.Location;
    private static string FileVersion => FixtureAssembly.GetCustomAttribute<AssemblyFileVersionAttribute>()!.Version;

    [Fact]
    public async Task AcceptsExactVersionWithoutNeedingFingerprint()
    {
        var identity = await ExecutableCompatibility.VerifyAsync(ImagePath, new([FileVersion]));

        Assert.Equal(FileVersion, identity.FileVersion);
        Assert.Null(identity.Sha256);
    }

    [Fact]
    public async Task InspectionReturnsTheActualVersionAndFingerprint()
    {
        var expected = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(ImagePath)));

        var identity = await ExecutableCompatibility.InspectAsync(ImagePath);

        Assert.Equal(new ExecutableIdentity(FileVersion, expected), identity);
    }

    [Fact]
    public async Task AcceptsMatchingFingerprintRegardlessOfLetterCase()
    {
        var expected = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(ImagePath)));
        var identity = await ExecutableCompatibility.VerifyAsync(ImagePath,
            new([FileVersion], [expected.ToLowerInvariant()]));

        Assert.Equal(expected, identity.Sha256);
    }

    [Fact]
    public async Task RejectsAnUnlistedVersion()
    {
        var unsupported = FileVersion + ".0";
        var compatibility = new CompatibilityProfile([unsupported]);
        var failure = await Assert.ThrowsAsync<TrainerException>(() =>
            ExecutableCompatibility.VerifyAsync(ImagePath, compatibility));

        Assert.Contains("file version", failure.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(FileVersion, failure.Message, StringComparison.Ordinal);
        Assert.Contains(unsupported, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RejectsAnUnlistedFingerprintForAnOtherwiseCompatibleVersion()
    {
        var observed = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(ImagePath)));
        var incompatible = (observed[0] == '0' ? '1' : '0') + observed[1..];
        var compatibility = new CompatibilityProfile([FileVersion], [incompatible]);
        var failure = await Assert.ThrowsAsync<TrainerException>(() =>
            ExecutableCompatibility.VerifyAsync(ImagePath, compatibility));

        Assert.Contains("SHA-256 fingerprint", failure.Message, StringComparison.Ordinal);
        Assert.Contains(observed, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReportsWhenAnExecutableCannotBeRead()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".exe");
        var failure = await Assert.ThrowsAsync<TrainerException>(() =>
            ExecutableCompatibility.VerifyAsync(path, new([FileVersion])));

        Assert.Contains("Could not read", failure.Message, StringComparison.Ordinal);
        Assert.Contains(Path.GetFileName(path), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReportsWhenAnExecutableHasNoVersion()
    {
        var path = Path.GetTempFileName();
        try
        {
            var failure = await Assert.ThrowsAsync<TrainerException>(() =>
                ExecutableCompatibility.VerifyAsync(path, new([FileVersion])));

            Assert.Contains("no readable file version", failure.Message, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task HonorsCancellationBeforeOpeningTheExecutable()
    {
        using var stop = new CancellationTokenSource();
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ExecutableCompatibility.VerifyAsync("missing.exe", new([FileVersion]), stop.Token));
    }
}
