using System.Collections.Concurrent;
using Trainer.Core.Abstractions;

namespace Trainer.Desktop.Services;

internal sealed class DiagnosticBuffer : IDiagnostics
{
    private const int Capacity = 200;
    private readonly ConcurrentQueue<DiagnosticEntry> _pending = new();

    public void Write(DiagnosticEntry entry)
    {
        _pending.Enqueue(entry);
        while (_pending.Count > Capacity)
            _pending.TryDequeue(out _);
    }

    public void DrainTo(IList<string> lines)
    {
        while (_pending.TryDequeue(out var entry))
        {
            var process = entry.ProcessId is { } pid ? $" · PID {pid}" : "";
            lines.Insert(0, $"{entry.Timestamp.ToLocalTime():HH:mm:ss} · {entry.Level} · {entry.Event}{process} · {entry.Message}");
        }

        while (lines.Count > Capacity)
            lines.RemoveAt(lines.Count - 1);
    }
}
