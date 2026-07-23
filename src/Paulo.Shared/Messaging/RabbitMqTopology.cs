using RabbitMQ.Client;

namespace Paulo.Shared.Messaging;

public static class RabbitMqTopology
{
    public static Task DeclareTopicExchangeAsync(
        IChannel channel,
        string exchange,
        bool durable = true,
        CancellationToken cancellationToken = default) =>
        channel.ExchangeDeclareAsync(
            exchange,
            ExchangeType.Topic,
            durable: durable,
            autoDelete: false,
            cancellationToken: cancellationToken);

    public static async Task DeclareQueueBindingAsync(
        IChannel channel,
        RabbitMqQueueBinding binding,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(binding.DeadLetterExchange) &&
            !string.IsNullOrWhiteSpace(binding.DeadLetterQueue) &&
            !string.IsNullOrWhiteSpace(binding.DeadLetterRoutingKey))
        {
            await channel.ExchangeDeclareAsync(
                binding.DeadLetterExchange,
                ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            await channel.QueueDeclareAsync(
                binding.DeadLetterQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: cancellationToken);

            await channel.QueueBindAsync(
                binding.DeadLetterQueue,
                binding.DeadLetterExchange,
                binding.DeadLetterRoutingKey,
                cancellationToken: cancellationToken);
        }

        IDictionary<string, object?>? queueArgs = null;
        if (!string.IsNullOrWhiteSpace(binding.DeadLetterExchange) &&
            !string.IsNullOrWhiteSpace(binding.DeadLetterRoutingKey))
        {
            queueArgs = new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = binding.DeadLetterExchange,
                ["x-dead-letter-routing-key"] = binding.DeadLetterRoutingKey
            };
        }

        await channel.QueueDeclareAsync(
            binding.Queue,
            durable: binding.Durable,
            exclusive: false,
            autoDelete: false,
            arguments: queueArgs,
            cancellationToken: cancellationToken);

        var routingKeys = binding.RoutingKeys
            .Where(static k => !string.IsNullOrWhiteSpace(k))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        foreach (var exchange in binding.Exchanges
                     .Where(static e => !string.IsNullOrWhiteSpace(e))
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            await channel.ExchangeDeclareAsync(
                exchange,
                binding.ExchangeType,
                durable: binding.Durable,
                autoDelete: false,
                cancellationToken: cancellationToken);

            foreach (var routingKey in routingKeys)
            {
                await channel.QueueBindAsync(
                    binding.Queue,
                    exchange,
                    routingKey,
                    cancellationToken: cancellationToken);
            }
        }
    }
}

public sealed class RabbitMqQueueBinding
{
    public required string Queue { get; init; }
    public IReadOnlyList<string> Exchanges { get; init; } = Array.Empty<string>();
    public string ExchangeType { get; init; } = "topic";
    public IReadOnlyList<string> RoutingKeys { get; init; } = Array.Empty<string>();
    public ushort PrefetchCount { get; init; } = 1;
    public bool Durable { get; init; } = true;
    public string? DeadLetterExchange { get; init; }
    public string? DeadLetterQueue { get; init; }
    public string? DeadLetterRoutingKey { get; init; }
}

public sealed class RabbitMqDelivery
{
    public required string Exchange { get; init; }
    public required string RoutingKey { get; init; }
    public required ReadOnlyMemory<byte> Body { get; init; }
    public bool Redelivered { get; init; }
    public ulong DeliveryTag { get; init; }
}
