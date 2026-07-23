namespace Paulo.Shared.Abstractions;

public interface IIdempotencyStore
{
    Task<bool> TryAcquireAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default);

    Task<IdempotencyLeaseResult> TryBeginAsync(
        string key,
        TimeSpan leaseTtl,
        CancellationToken cancellationToken = default);

    Task CompleteAsync(string key, TimeSpan retentionTtl, CancellationToken cancellationToken = default);

    Task ReleaseAsync(string key, CancellationToken cancellationToken = default);
}

public enum IdempotencyLeaseResult
{
    Acquired,
    AlreadyCompleted,
    InFlight
}

/// <summary>Publishes integration events to a message broker (typically RabbitMQ topic exchange).</summary>
public interface IIntegrationEventPublisher
{
    Task PublishAsync(
        string exchange,
        string routingKey,
        object payload,
        CancellationToken cancellationToken = default);
}
