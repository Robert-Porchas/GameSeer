using System.Text.Json;
using Trainer.Core.Abstractions;
using Trainer.Core.Cheats;
using Trainer.Core.Memory;
using Trainer.Core.Models;

namespace Trainer.Games.Fixture;

public static class ControlledFixture
{
    public const string ExecutableName = "Trainer.TestTarget.exe";
    public const long LayoutMarker = 0x4753454552465831;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static ulong FindRoot(ProcessCandidate process, IMemoryService memory)
    {
        if (!string.Equals(process.ExecutableName, ExecutableName, StringComparison.OrdinalIgnoreCase))
            throw new TrainerException("The controlled layout provider requires the GameSeer test target.");

        var descriptor = ReadDescriptor(process.Id);
        if (descriptor.ProcessId != process.Id || descriptor.CreationFileTime != process.CreationFileTime ||
            descriptor.LayoutVersion != 1)
            throw new TrainerException("The test target layout does not match the selected process instance.");

        ValidateLayout(memory, descriptor.RootAddress);
        return descriptor.RootAddress;
    }

    internal static void ValidateLayout(IMemoryService memory, ulong rootAddress)
    {
        var marker = PointerPath.Resolve(memory, rootAddress, [0]);
        if (memory.Read<long>(marker) != LayoutMarker)
            throw new TrainerException("The test target memory layout marker did not match.");
    }

    internal static void ValidateField(IReadOnlyList<long> offsets, MemoryValueType type)
    {
        if (offsets.Count != 1)
            throw new TrainerException("Select one documented field in the test target data block.");

        var valid = (offsets[0], type) is
            (8 or 12 or 20 or 24, MemoryValueType.Int32) or
            (16, MemoryValueType.Float32) or
            (32, MemoryValueType.Int64);
        if (!valid)
            throw new TrainerException("The test target field offset and numeric type do not match.");
    }

    private static Descriptor ReadDescriptor(int processId)
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var path = Path.Combine(local, "GameSeer", "fixture", $"{processId}.json");
        try
        {
            using var file = File.OpenRead(path);
            if (file.Length > 4096)
                throw new TrainerException("The test target layout descriptor is too large.");

            return JsonSerializer.Deserialize<Descriptor>(file, Json) ??
                throw new TrainerException("The test target layout descriptor is empty.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new TrainerException("Cannot read the test target layout. Start the GameSeer test target and retry.", error);
        }
    }

    private sealed record Descriptor(int ProcessId, long CreationFileTime, int LayoutVersion, ulong RootAddress);
}
