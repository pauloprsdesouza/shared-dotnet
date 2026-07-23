using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Paulo.Shared.Json;
using Paulo.Shared.Options;
using RabbitMQ.Client;

namespace Paulo.Shared.Messaging;

public interface IRabbitMqJsonPublisher
{
    Task PublishJsonAsync(
        string exchange,
        string routingKey,
        string json,
        CancellationToken cancellationToken = default);

    Task PublishAsync<T>(
        string exchange,
        string routingKey,
        T payload,
        JsonSerializerOptions? options = null,
        CancellationToken cancellationToken = default);
}

public sealed class RabbitMqJsonPublisher : IRabbitMqJsonPublisher, IAsyncDisposable
{
    private readonly IRabbitMqConnectionFactory _connectionFactory;
    private readonly IOptions<RabbitMqOptions> _options;
    private readonly ILogger<RabbitMqJsonPublisher> _logger;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private readonly HashSet<string> _declaredExchanges = new(StringComparer.OrdinalIgnoreCase);
    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqJsonPublisher(
        IRabbitMqConnectionFactory connectionFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqJsonPublisher> logger)
    {
        _connectionFactory = connectionFactory;
        _options = options;
        _logger = logger;
    }

    public Task PublishAsync<T>(
        string exchange,
        string routingKey,
        T payload,
        JsonSerializerOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Value.Enabled)
        {
            _logger.LogDebug("RabbitMQ disabled; skip publish {Exchange}/{RoutingKey}", exchange, routingKey);
            return Task.CompletedTask;
        }

        var json = SharedJson.Serialize(payload, options ?? SharedJson.CamelCase);
        return PublishJsonAsync(exchange, routingKey, json, cancellationToken);
    }

    public async Task PublishJsonAsync(
        string exchange,
        string routingKey,
        string json,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Value.Enabled)
        {
            _logger.LogDebug("RabbitMQ disabled; skip publish {Exchange}/{RoutingKey}", exchange, routingKey);
            return;
        }

        var channel = await EnsureChannelAsync(exchange, cancellationToken);
        var body = Encoding.UTF8.GetBytes(json);
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
        };

        await channel.BasicPublishAsync(
            exchange,
            routingKey,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation("Published message to {Exchange}/{RoutingKey}", exchange, routingKey);
    }

    private async Task<IChannel> EnsureChannelAsync(string exchange, CancellationToken cancellationToken)
    {
        await _initLock.WaitAsync(cancellationToken);
        try
        {
            if (_channel is null || !_channel.IsOpen)
            {
                _connection = await _connectionFactory.CreateConnectionAsync(cancellationToken);
                var channelOptions = new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true);
                _channel = await _connection.CreateChannelAsync(channelOptions, cancellationToken);
            }

            if (_declaredExchanges.Add(exchange))
            {
                await RabbitMqTopology.DeclareTopicExchangeAsync(_channel, exchange, cancellationToken: cancellationToken);
            }

            return _channel;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync();
            await _channel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }

        _initLock.Dispose();
    }
}
