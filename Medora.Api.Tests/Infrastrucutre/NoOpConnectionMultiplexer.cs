using StackExchange.Redis;
using StackExchange.Redis.Maintenance;
using StackExchange.Redis.Profiling;
using System.Net;

internal sealed class NoOpConnectionMultiplexer : IConnectionMultiplexer
{
    public string Configuration => "localhost:6379";
    public string ClientName => "test";
    public int TimeoutMilliseconds => 0;
    public long OperationCount => 0;
    public bool PreserveAsyncOrder { get => false; set { } }
    public bool IsConnected => false;
    public bool IsConnecting => false;
    public bool IncludeDetailInExceptions { get => false; set { } }
    public int StormLogThreshold { get => 0; set { } }

    public event EventHandler<RedisErrorEventArgs>? ErrorMessage;
    public event EventHandler<ConnectionFailedEventArgs>? ConnectionFailed;
    public event EventHandler<InternalErrorEventArgs>? InternalError;
    public event EventHandler<ConnectionFailedEventArgs>? ConnectionRestored;
    public event EventHandler<EndPointEventArgs>? ConfigurationChanged;
    public event EventHandler<EndPointEventArgs>? ConfigurationChangedBroadcast;
    public event EventHandler<ServerMaintenanceEvent>? ServerMaintenanceEvent;
    public event EventHandler<HashSlotMovedEventArgs>? HashSlotMoved;

    public void AddLibraryNameSuffix(string suffix)
    {
        throw new NotSupportedException();
    }

    public void Close(bool allowCommandsToComplete = true) { }
    public Task CloseAsync(bool allowCommandsToComplete = true) => Task.CompletedTask;
    public bool Configure(TextWriter? log = null) => false;
    public Task<bool> ConfigureAsync(TextWriter? log = null) => Task.FromResult(false);
    public void Dispose() { }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    public void ExportConfiguration(Stream destination, ExportOptions options = ExportOptions.All) { }
    public ServerCounters GetCounters() => null;
    public IDatabase GetDatabase(int db = -1, object? asyncState = null)
        => throw new NotSupportedException("Redis não disponível em testes.");
    public EndPoint[] GetEndPoints(bool configuredOnly = false) => [];

    public int GetHashSlot(RedisKey key)
    {
        throw new NotSupportedException();
    }

    public IServer GetServer(string host, int port, object? asyncState = null)
        => throw new NotSupportedException();
    public IServer GetServer(string hostAndPort, object? asyncState = null)
        => throw new NotSupportedException();
    public IServer GetServer(IPAddress host, int port)
        => throw new NotSupportedException();
    public IServer GetServer(EndPoint endpoint, object? asyncState = null)
        => throw new NotSupportedException();

    public IServer GetServer(RedisKey key, object? asyncState = null, CommandFlags flags = CommandFlags.None)
    {
        throw new NotSupportedException();
    }

    public IServer[] GetServers() => [];
    public string GetStatus() => "test-noop";
    public void GetStatus(TextWriter log) { }
    public string GetStormLog() => string.Empty;
    public ISubscriber GetSubscriber(object? asyncState = null)
        => throw new NotSupportedException();
    public int HashSlot(RedisKey key) => 0;
    public long PublishReconfigure(CommandFlags flags = CommandFlags.None) => 0;
    public Task<long> PublishReconfigureAsync(CommandFlags flags = CommandFlags.None) => Task.FromResult(0L);
    public void RegisterProfiler(Func<ProfilingSession?> profilingSessionProvider) { }
    public void ResetStormLog() { }
    public void Wait(Task task) { }
    public T Wait<T>(Task<T> task) => task.GetAwaiter().GetResult();
    public void WaitAll(params Task[] tasks) { }
}
