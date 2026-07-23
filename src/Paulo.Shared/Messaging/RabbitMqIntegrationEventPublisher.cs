using Microsoft.Extensions.Logging;
using Paulo.Shared.Abstractions;

namespace Paulo.Shared.Messaging;

public sealed class RabbitMqIntegrationEventPublisher(
    IRabbitMqJsonPublisher publisher,
    ILogger<RabbitMqIntegrationEventPublisher> logger) : IIntegrationEventPublisher
{
    public async Task PublishAsync(
        string exchange,
        string routingKey,
        object payload,
        CancellationToken cancellationToken = default)
    {
        await publisher.PublishAsync(exchange, routingKey, payload, cancellationToken: cancellationToken);
        logger.LogDebug("Integration event published {Exchange}/{RoutingKey}", exchange, routingKey);
    }
}
