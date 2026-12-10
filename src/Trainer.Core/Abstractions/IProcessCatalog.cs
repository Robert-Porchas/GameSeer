using Trainer.Core.Models;

namespace Trainer.Core.Abstractions;

public interface IProcessCatalog
{
    IReadOnlyList<ProcessCandidate> FindByExecutable(string executableName);
    ProcessCandidate? FindById(int processId);
    IProcessConnection Connect(ProcessCandidate candidate);
}

public interface IProcessConnection : IDisposable
{
    ProcessCandidate Process { get; }
    bool IsAlive { get; }
}
