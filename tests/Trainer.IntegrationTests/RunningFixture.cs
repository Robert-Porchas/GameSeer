using System.Diagnostics;
using System.Text.Json;

namespace Trainer.IntegrationTests;

internal sealed class RunningFixture(Process process) : IAsyncDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public int Id => process.Id;

    public static async Task<RunningFixture> StartAsync()
    {
        var start = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "fixture", "Trainer.TestTarget.exe"))
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        start.ArgumentList.Add("--headless");
        var fixture = new RunningFixture(Process.Start(start) ?? throw new InvalidOperationException("Fixture launch failed."));
        try
        {
            Assert.Equal("READY", await fixture.ReadLineAsync());
            return fixture;
        }
        catch
        {
            await fixture.DisposeAsync();
            throw;
        }
    }

    public async Task<State> GetStateAsync(string command = "state")
    {
        await process.StandardInput.WriteLineAsync(command);
        return JsonSerializer.Deserialize<State>(await ReadLineAsync(), Json)
            ?? throw new InvalidOperationException("The fixture reported an empty state.");
    }

    public async Task QuitAsync()
    {
        await process.StandardInput.WriteLineAsync("quit");
        await process.WaitForExitAsync().WaitAsync(Timeout);
        Assert.Equal(0, process.ExitCode);
    }

    public async ValueTask DisposeAsync()
    {
        using (process)
        {
            if (!process.HasExited)
            {
                process.Kill();
                await process.WaitForExitAsync().WaitAsync(Timeout);
            }
        }
    }

    private async Task<string> ReadLineAsync()
    {
        var line = await process.StandardOutput.ReadLineAsync().WaitAsync(Timeout);
        if (line is null)
        {
            var error = await process.StandardError.ReadToEndAsync().WaitAsync(Timeout);
            throw new InvalidOperationException($"The fixture closed its output. {error}");
        }

        return line;
    }

    internal sealed record State(int Health, int MaximumHealth, float Stamina, int Gold,
        int Ammunition, long Experience);
}
