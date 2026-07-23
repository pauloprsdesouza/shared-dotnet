using Paulo.Shared.Abstractions;
using StackExchange.Redis;

namespace Paulo.Shared.Redis;

public sealed class RedisIdempotencyStore(RedisConnection redis) : IIdempotencyStore
{
    private const string InFlightValue = "inflight";
    private const string DoneValue = "done";

    public async Task<bool> TryAcquireAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        var db = await redis.GetDatabaseAsync(cancellationToken);
        return await db.StringSetAsync(key, DoneValue, ttl, When.NotExists);
    }

    public async Task<IdempotencyLeaseResult> TryBeginAsync(
        string key,
        TimeSpan leaseTtl,
        CancellationToken cancellationToken = default)
    {
        var db = await redis.GetDatabaseAsync(cancellationToken);
        var acquired = await db.StringSetAsync(key, InFlightValue, leaseTtl, When.NotExists);
        if (acquired)
        {
            return IdempotencyLeaseResult.Acquired;
        }

        var current = await db.StringGetAsync(key);
        if (!current.HasValue)
        {
            acquired = await db.StringSetAsync(key, InFlightValue, leaseTtl, When.NotExists);
            return acquired ? IdempotencyLeaseResult.Acquired : IdempotencyLeaseResult.InFlight;
        }

        return string.Equals(current.ToString(), DoneValue, StringComparison.OrdinalIgnoreCase)
            ? IdempotencyLeaseResult.AlreadyCompleted
            : IdempotencyLeaseResult.InFlight;
    }

    public async Task CompleteAsync(string key, TimeSpan retentionTtl, CancellationToken cancellationToken = default)
    {
        var db = await redis.GetDatabaseAsync(cancellationToken);
        await db.StringSetAsync(key, DoneValue, retentionTtl);
    }

    public async Task ReleaseAsync(string key, CancellationToken cancellationToken = default)
    {
        var db = await redis.GetDatabaseAsync(cancellationToken);
        var current = await db.StringGetAsync(key);
        if (current.HasValue &&
            string.Equals(current.ToString(), InFlightValue, StringComparison.OrdinalIgnoreCase))
        {
            await db.KeyDeleteAsync(key);
        }
    }
}
