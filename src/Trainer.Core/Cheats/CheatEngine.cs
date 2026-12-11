using System.Collections.Concurrent;
using Trainer.Core.Abstractions;
using Trainer.Core.Models;
using Trainer.Core.Sessions;

namespace Trainer.Core.Cheats;

public sealed class CheatEngine : IAsyncDisposable
{
    private readonly ProcessSession _session;
    private readonly IMemoryService _memory;
    private readonly IDiagnostics? _diagnostics;
    private readonly Dictionary<string, FreezeRun> _freezes = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, CheatStatus> _statuses = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _transitions = new(1);
    private readonly Lock _memoryGate = new();
    private readonly Lazy<Task> _dispose;
    private bool _disposed;

    public CheatEngine(ProcessSession session, IMemoryService memory, IDiagnostics? diagnostics = null)
    {
        _session = session;
        _memory = memory;
        _diagnostics = diagnostics;
        _dispose = new(() => StopAllAsync(dispose: true));
    }

    public CheatStatus GetStatus(string cheatId) =>
        _statuses.TryGetValue(cheatId, out var status) ? status : new(CheatState.Inactive);

    public async Task<CheatActivationResult> ToggleAsync(CheatDefinition cheat, CheatValue value,
        CancellationToken cancellationToken = default)
    {
        await _transitions.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_disposed || !_session.IsActive)
                return new(false, false, "Attach to a running game before using cheats.");

            if (_freezes.Remove(cheat.Id, out var existing))
            {
                var wasActive = !existing.Completion.IsCompleted;
                await existing.StopAsync().ConfigureAwait(false);
                if (wasActive)
                {
                    _statuses[cheat.Id] = new(CheatState.Inactive);
                    return new(true, false, "Cheat disabled.");
                }
            }

            var interval = cheat.Behavior.RepeatInterval;
            if (interval is { TotalMilliseconds: < 20 or > 60000 })
                return Fail(cheat.Id, "The freeze interval must be between 20 ms and 60 seconds.");

            try
            {
                Execute(cheat, value, cancellationToken);
            }
            catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                return Fail(cheat.Id, error.Message);
            }

            if (interval is null)
            {
                _statuses[cheat.Id] = new(CheatState.Inactive);
                return new(true, false, "Value updated.");
            }

            var stop = CancellationTokenSource.CreateLinkedTokenSource(_session.Ended);
            _statuses[cheat.Id] = new(CheatState.Active);
            var completion = Task.Run(() => RunFreezeAsync(cheat, value, interval.Value, stop.Token));
            _freezes.Add(cheat.Id, new(stop, completion));
            return new(true, true, "Cheat enabled.");
        }
        finally
        {
            _transitions.Release();
        }
    }

    public Task DisableAllAsync() => StopAllAsync(dispose: false);

    public ValueTask DisposeAsync() => new(_dispose.Value);

    private async Task StopAllAsync(bool dispose)
    {
        await _transitions.WaitAsync().ConfigureAwait(false);
        try
        {
            _disposed |= dispose;
            await Task.WhenAll(_freezes.Values.Select(freeze => freeze.StopAsync())).ConfigureAwait(false);
            foreach (var id in _freezes.Keys)
                _statuses[id] = new(CheatState.Inactive);

            _freezes.Clear();
        }
        finally
        {
            _transitions.Release();
        }
    }

    private async Task RunFreezeAsync(CheatDefinition cheat, CheatValue value, TimeSpan interval,
        CancellationToken stop)
    {
        try
        {
            using var timer = new PeriodicTimer(interval);
            while (await timer.WaitForNextTickAsync(stop).ConfigureAwait(false))
                Execute(cheat, value, stop);

            _statuses[cheat.Id] = new(CheatState.Inactive);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            _statuses[cheat.Id] = new(CheatState.Inactive);
        }
        catch (Exception error)
        {
            if (stop.IsCancellationRequested)
                _statuses[cheat.Id] = new(CheatState.Inactive);
            else
                Fail(cheat.Id, error.Message);
        }
    }

    private void Execute(CheatDefinition cheat, CheatValue value, CancellationToken stop)
    {
        lock (_memoryGate)
        {
            stop.ThrowIfCancellationRequested();
            if (!_session.IsActive)
                throw new TrainerException("The process session has ended.");

            var address = cheat.ResolveAddress();
            stop.ThrowIfCancellationRequested();
            if (!_session.IsActive)
                throw new TrainerException("The process session has ended.");

            cheat.Behavior.Execute(_memory, address, value);
        }
    }

    private CheatActivationResult Fail(string cheatId, string message)
    {
        _statuses[cheatId] = new(CheatState.Faulted, message);
        _diagnostics?.Write(new(DiagnosticLevel.Warning, "cheat.execution.failed", $"{cheatId}: {message}",
            _session.Process.Id));
        return new(false, false, message);
    }

    private sealed record FreezeRun(CancellationTokenSource Stop, Task Completion)
    {
        public async Task StopAsync()
        {
            using (Stop)
            {
                await Stop.CancelAsync().ConfigureAwait(false);
                await Completion.ConfigureAwait(false);
            }
        }
    }
}
