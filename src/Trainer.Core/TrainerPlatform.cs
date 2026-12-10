using System.Runtime.InteropServices;

namespace Trainer.Core;

public static class TrainerPlatform
{
    public static bool IsSupported => OperatingSystem.IsWindows() &&
        RuntimeInformation.OSArchitecture == Architecture.X64 &&
        RuntimeInformation.ProcessArchitecture == Architecture.X64;
}
