using Trainer.Core;

namespace Trainer.Windows.Tests;

public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (!TrainerPlatform.IsSupported)
            Skip = "Requires native Windows x64.";
    }
}
