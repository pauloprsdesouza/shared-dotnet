using Microsoft.Extensions.Options;
using Paulo.Shared.Options;
using StackExchange.Redis;

namespace Paulo.Shared.Redis;

/// <summary>Shared Redis multiplexer — one connection per process.</summary>
public sealed class RedisConnection(IOptions<RedisOptions> options) : IAsyncDisposable
{
    private readonly RedisOptions _options = options.Value;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private IConnectionMultiplexer? _connection;

    public async Task<IDatabase> GetDatabaseAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is not null)
        {
            return _connection.GetDatabase();
        }

        await _initLock.WaitAsync(cancellationToken);
        try
        {
            _connection ??= await ConnectionMultiplexer.ConnectAsync(_options.ConnectionString);
            return _connection.GetDatabase();
        }
        finally
        {
            _initLock.Release();
        }
    }

    public IConnectionMultiplexer Multiplexer =>
        _connection ?? throw new InvalidOperationException("Redis connection not initialized. Call GetDatabaseAsync first.");

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }

        _initLock.Dispose();
    }
}
