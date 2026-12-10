using Trainer.Core.Abstractions;
using Trainer.Core.Models;

namespace Trainer.Core.Sessions;

public sealed class ProcessSession : IAsyncDisposable
{
    private readonly CancellationTokenSource _detach = new();
    private readonly CancellationTokenSource _ended = new();
    private readonly Task _monitor;
    private readonly Lazy<Task> _dispose;

    public ProcessSession(IProcessConnection connection, IDiagnostics? diagnostics = null,
        TimeSpan? checkInterval = null)
    {
        ArgumentNullException.ThrowIfNull(connection);
        var interval = checkInterval ?? TimeSpan.FromMilliseconds(200);
        ArgumentOutOfRangeException.ThrowIfLessThan(interval, TimeSpan.FromMilliseconds(1));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(interval, TimeSpan.FromMinutes(1));

        Process = connection.Process;
        Ended = _ended.Token;
        _monitor = MonitorAsync(connection, diagnostics, interval);
        _dispose = new Lazy<Task>(DetachAsync);
    }

    public ProcessCandidate Process { get; }
    public CancellationToken Ended { get; }
    public bool IsActive => !Ended.IsCancellationRequested;

    public ValueTask DisposeAsync() => new(_dispose.Value);

    private async Task DetachAsync()
    {
        try
        {
            await _detach.CancelAsync().ConfigureAwait(false);
            await _monitor.ConfigureAwait(false);
        }
        finally
        {
            _detach.Dispose();
            _ended.Dispose();
        }
    }

    private async Task MonitorAsync(IProcessConnection connection, IDiagnostics? diagnostics,
        TimeSpan interval)
    {
        try
        {
            using var timer = new PeriodicTimer(interval);
            while (!_detach.IsCancellationRequested && connection.IsAlive)
                await timer.WaitForNextTickAsync(_detach.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_detach.IsCancellationRequested)
        {
            // Detach interrupts the timer wait.
        }
        catch (TrainerException error)
        {
            diagnostics?.Write(new(DiagnosticLevel.Warning, "process.monitor", error.Message, Process.Id));
        }
        finally
        {
            try
            {
                await _ended.CancelAsync().ConfigureAwait(false);
            }
            finally
            {
                connection.Dispose();
                diagnostics?.Write(new(DiagnosticLevel.Information, "process.session.ended",
                    "Process session ended.", Process.Id));
            }
        }
    }
}
