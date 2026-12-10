using Trainer.Core.Abstractions;
using Trainer.Core.Models;
using Trainer.Core.Sessions;

namespace Trainer.Core.Tests;

public sealed class ProcessSessionTests
{
    [Fact]
    public async Task ExitEndsSessionAndReleasesConnection()
    {
        var connection = new Connection();
        await using var session = new ProcessSession(connection, checkInterval: TimeSpan.FromMilliseconds(5));
        Assert.True(session.IsActive);
        connection.Alive = false;
        await connection.Disposed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(session.IsActive);
        Assert.True(session.Ended.IsCancellationRequested);
    }

    [Fact]
    public async Task ConcurrentDetachReleasesConnectionOnce()
    {
        var connection = new Connection();
        var session = new ProcessSession(connection);
        await Task.WhenAll(session.DisposeAsync().AsTask(), session.DisposeAsync().AsTask());
        Assert.Equal(1, connection.DisposeCount);
        Assert.False(session.IsActive);
    }

    private sealed class Connection : IProcessConnection
    {
        public volatile bool Alive = true;
        public int DisposeCount;
        public TaskCompletionSource Disposed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public ProcessCandidate Process { get; } = new(42, 1, "Fixture.exe");
        public bool IsAlive => Alive;

        public void Dispose()
        {
            Interlocked.Increment(ref DisposeCount);
            Disposed.TrySetResult();
        }
    }
}
