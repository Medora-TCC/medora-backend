using RabbitMQ.Client;
using RabbitMQ.Client.Events;

internal sealed class NoOpRabbitConnection : IConnection
{
    public ushort ChannelMax => 0;
    public IDictionary<string, object?> ClientProperties => new Dictionary<string, object?>();
    public ShutdownEventArgs? CloseReason => null;
    public AmqpTcpEndpoint Endpoint => new("localhost");
    public uint FrameMax => 0;
    public TimeSpan Heartbeat => TimeSpan.Zero;
    public bool IsOpen => false;
    public AmqpTcpEndpoint[] KnownHosts => [];
    public IProtocol Protocol => throw new NotSupportedException();
    public IDictionary<string, object?> ServerProperties => new Dictionary<string, object?>();
    public IEnumerable<ShutdownReportEntry> ShutdownReport => [];
    public string ClientProvidedName => "test";
    public int LocalPort => 0;
    public int RemotePort => 0;

    public event EventHandler<CallbackExceptionEventArgs>? CallbackException;
    public event EventHandler<ConnectionBlockedEventArgs>? ConnectionBlocked;
    public event EventHandler<ShutdownEventArgs>? ConnectionShutdown;
    public event EventHandler? ConnectionUnblocked;
    public event EventHandler<ConsumerTagChangedAfterRecoveryEventArgs>? ConsumerTagChangeAfterRecovery;
    public event EventHandler<QueueNameChangedAfterRecoveryEventArgs>? QueueNameChangeAfterRecovery;
    public event EventHandler<AsyncEventArgs>? RecoverySucceeded;
    public event EventHandler<ConnectionRecoveryErrorEventArgs>? ConnectionRecoveryError;
    public event AsyncEventHandler<CallbackExceptionEventArgs> CallbackExceptionAsync;
    public event AsyncEventHandler<ShutdownEventArgs> ConnectionShutdownAsync;
    public event AsyncEventHandler<AsyncEventArgs> RecoverySucceededAsync;
    public event AsyncEventHandler<ConnectionRecoveryErrorEventArgs> ConnectionRecoveryErrorAsync;
    public event AsyncEventHandler<ConsumerTagChangedAfterRecoveryEventArgs> ConsumerTagChangeAfterRecoveryAsync;
    public event AsyncEventHandler<QueueNameChangedAfterRecoveryEventArgs> QueueNameChangedAfterRecoveryAsync;
    public event AsyncEventHandler<RecoveringConsumerEventArgs> RecoveringConsumerAsync;
    public event AsyncEventHandler<ConnectionBlockedEventArgs> ConnectionBlockedAsync;
    public event AsyncEventHandler<AsyncEventArgs> ConnectionUnblockedAsync;

    public void Abort(ushort reasonCode, string reasonText, TimeSpan timeout) { }
    public void Abort(TimeSpan timeout) { }
    public void Abort(ushort reasonCode, string reasonText) { }
    public void Abort() { }
    public void Close(ushort reasonCode, string reasonText, TimeSpan timeout) { }
    public void Close(TimeSpan timeout) { }
    public void Close(ushort reasonCode, string reasonText) { }
    public void Close() { }

    public Task CloseAsync(ushort reasonCode, string reasonText, TimeSpan timeout, bool abort, CancellationToken cancellationToken = default)
    => Task.CompletedTask;

    public IChannel CreateChannel(ushort? consumerDispatchConcurrency = null)
        => throw new NotSupportedException("RabbitMQ não disponível em testes.");
    public Task<IChannel> CreateChannelAsync(ushort? consumerDispatchConcurrency = null, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<IChannel> CreateChannelAsync(CreateChannelOptions? options = null, CancellationToken cancellationToken = default)
    => throw new NotSupportedException("RabbitMQ não disponível em testes.");

    public void Dispose() { }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    public void UpdateSecret(string newSecret, string reason) { }
    public Task UpdateSecretAsync(string newSecret, string reason, CancellationToken ct = default)
        => Task.CompletedTask;
}