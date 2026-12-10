using System.Diagnostics;
using Trainer.Core.Models;
using Trainer.Core.Sessions;
using Trainer.Windows.Processes;

namespace Trainer.Windows.Tests;

public sealed class ProcessCatalogTests
{
    [WindowsFact]
    public void FindsCurrentProcessAndRejectsStaleIdentity()
    {
        var catalog = new WindowsProcessCatalog();
        var process = Assert.IsType<ProcessCandidate>(catalog.FindById(Environment.ProcessId));

        Assert.True(Path.IsPathFullyQualified(process.ExecutablePath));
        Assert.Contains(process, catalog.FindByExecutable(process.ExecutableName.ToUpperInvariant()));
        Assert.Throws<TrainerException>(() => catalog.Connect(process with { CreationFileTime = 0 }));
        Assert.Throws<TrainerException>(() => catalog.Connect(process with { ExecutablePath = "Another.exe" }));

        using var connection = catalog.Connect(process);
        Assert.True(connection.IsAlive);
        Assert.Equal(process, connection.Process);
    }

    [WindowsFact]
    public async Task DetectsChildProcessExit()
    {
        using var child = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
        {
            Arguments = "/d /q",
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        }) ?? throw new InvalidOperationException("Failed to start the process fixture.");

        try
        {
            var catalog = new WindowsProcessCatalog();
            var process = Assert.IsType<ProcessCandidate>(catalog.FindById(child.Id));
            await using var session = new ProcessSession(catalog.Connect(process));
            Assert.True(session.IsActive);

            var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration = session.Ended.Register(ended.SetResult);
            await child.StandardInput.WriteLineAsync("exit");
            await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
            await ended.Task.WaitAsync(TimeSpan.FromSeconds(10));

            Assert.False(session.IsActive);
            Assert.Null(catalog.FindById(child.Id));
            Assert.Throws<TrainerException>(() => catalog.Connect(process));
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill();
                await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
            }
        }
    }
}
