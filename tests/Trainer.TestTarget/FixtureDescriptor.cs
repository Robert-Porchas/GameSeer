using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace Trainer.TestTarget;

internal sealed class FixtureDescriptor : IDisposable
{
    private readonly string _path;

    public FixtureDescriptor(ulong rootAddress)
    {
        using var process = Process.GetCurrentProcess();
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var directory = Path.Combine(localData, "GameSeer", "fixture");
        Directory.CreateDirectory(directory);

        _path = Path.Combine(directory, $"{process.Id}.json");
        var temporaryPath = Path.Combine(directory, $"{process.Id}.{Guid.NewGuid():N}.tmp");
        try
        {
            var descriptor = JsonSerializer.Serialize(new
            {
                processId = process.Id,
                creationFileTime = process.StartTime.ToUniversalTime().ToFileTimeUtc(),
                layoutVersion = 1,
                rootAddress
            });
            File.WriteAllText(temporaryPath, descriptor);
            File.Move(temporaryPath, _path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    public void Dispose() => File.Delete(_path);
}
