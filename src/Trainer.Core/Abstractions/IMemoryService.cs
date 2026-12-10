using Trainer.Core.Models;

namespace Trainer.Core.Abstractions;

public interface IMemoryService
{
    T Read<T>(ulong address) where T : unmanaged;
    void Write<T>(ulong address, T value) where T : unmanaged;
    MemoryModule GetModule(string executableName);
}
