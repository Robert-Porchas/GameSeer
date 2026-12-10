namespace Trainer.Core.Abstractions;

public interface IDiagnostics
{
    void Write(DiagnosticEntry entry);
}

public enum DiagnosticLevel { Information, Warning, Error }

public sealed record DiagnosticEntry(
    DiagnosticLevel Level,
    string Event,
    string Message,
    int? ProcessId = null)
{
    public DateTimeOffset Timestamp { get; } = DateTimeOffset.UtcNow;
}
