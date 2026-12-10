using System.Runtime.InteropServices;

namespace Trainer.Core.Tests;

public sealed class TrainerPlatformTests
{
    [Fact]
    public void SupportsOnlyWindowsX64()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            Assert.False(TrainerPlatform.IsSupported);
    }
}
