using System.Windows;
using Trainer.Core;

namespace Trainer.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        if (!TrainerPlatform.IsSupported)
        {
            MessageBox.Show("GameSeer requires Windows x64.", "GameSeer", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        base.OnStartup(e);
    }
}
