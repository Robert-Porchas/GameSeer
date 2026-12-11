using Trainer.Core.Models;
using Trainer.Core.Profiles;

namespace Trainer.Core.Tests;

public sealed class ProfileAddressTextTests
{
    [Fact]
    public void ConvertsHexAndSignedPointerStepsToSchemaNumbers()
    {
        var path = ProfileAddressText.ModulePath(" Target.exe ", "0x100", "24, -0X20, -0x8000000000000000", "cheat");

        Assert.Equal("Target.exe", path.Module);
        Assert.Equal(256, path.RootOffset);
        Assert.Equal([24, -32, long.MinValue], path.Offsets);
        Assert.Equal(ulong.MaxValue, ProfileAddressText.UnsignedNumber("0xFFFFFFFFFFFFFFFF", "expected guard"));
        Assert.Empty(ProfileAddressText.Offsets("", "cheat"));
    }

    [Theory]
    [InlineData("1,,2", "offset 2")]
    [InlineData("0x8000000000000000", "offset 1")]
    [InlineData("-0x8000000000000001", "offset 1")]
    public void IdentifiesTheInvalidPointerStep(string text, string message)
    {
        var error = Assert.Throws<TrainerException>(() => ProfileAddressText.Offsets(text, "cheat"));
        Assert.Contains(message, error.Message);
    }

    [Fact]
    public void RejectsNegativeModuleRootsAndGuardValues()
    {
        Assert.Throws<TrainerException>(() => ProfileAddressText.ModulePath("Target.exe", "-1", "", "cheat"));
        Assert.Throws<TrainerException>(() => ProfileAddressText.UnsignedNumber("-1", "expected guard"));
    }
}
