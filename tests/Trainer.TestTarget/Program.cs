using System.Windows;

namespace Trainer.TestTarget;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var headless = args is ["--headless"];
        try
        {
            if (args.Length > 0 && !headless)
                throw new ArgumentException("The only supported argument is --headless.");

            using var fixture = new FixtureMemory();
            using var descriptor = new FixtureDescriptor(fixture.RootAddress);
            if (headless)
                return RunHeadless(fixture);

            return new Application().Run(new MainWindow(fixture));
        }
        catch (Exception error)
        {
            if (headless)
                Console.Error.WriteLine(error);
            else
                MessageBox.Show(error.Message, "GameSeer Test Target", MessageBoxButton.OK, MessageBoxImage.Error);

            return 1;
        }
    }

    private static int RunHeadless(FixtureMemory fixture)
    {
        Console.WriteLine("READY");
        while (Console.ReadLine() is { } command)
        {
            switch (command)
            {
                case "state":
                    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(fixture.Read()));
                    break;
                case "step":
                    fixture.Step();
                    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(fixture.Read()));
                    break;
                case "quit":
                    return 0;
                default:
                    Console.WriteLine("ERROR Unknown command. Use state, step, or quit.");
                    break;
            }
        }

        return 0;
    }
}
