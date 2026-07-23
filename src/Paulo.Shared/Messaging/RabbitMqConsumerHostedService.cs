using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Paulo.Shared.Messaging;

/// <summary>
/// Generic reconnecting RabbitMQ consumer with serialized dispatch and nack/retry.
/// </summary>
public abstract class RabbitMqConsumerHostedService : BackgroundService
{
    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    private readonly IRabbitMqConnectionFactory _connectionFactory;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _dispatchGate = new(1, 1);

    protected RabbitMqConsumerHostedService(
        IRabbitMqConnectionFactory connectionFactory,
        ILogger logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    protected abstract string ConsumerName { get; }
    protected abstract bool IsEnabled { get; }
    protected abstract Task<RabbitMqQueueBinding> ResolveBindingAsync(CancellationToken cancellationToken);
    protected virtual int MaxDeliveryAttempts => 5;
    protected abstract Task HandleAsync(RabbitMqDelivery delivery, CancellationToken cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!IsEnabled)
        {
            _logger.LogInformation("{Consumer} is disabled", ConsumerName);
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            IConnection? connection = null;
            IChannel? channel = null;

            try
            {
                var binding = await ResolveBindingAsync(stoppingToken);
                if (binding.Exchanges.Count == 0)
                {
                    await Task.Delay(ReconnectDelay, stoppingToken);
                    continue;
                }

                connection = await _connectionFactory.CreateConnectionAsync(stoppingToken);
                channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await RabbitMqTopology.DeclareQueueBindingAsync(channel, binding, stoppingToken);
                await channel.BasicQosAsync(0, Math.Max((ushort)1, binding.PrefetchCount), false, stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    await _dispatchGate.WaitAsync(stoppingToken);
                    try
                    {
                        await DispatchAsync(channel, ea, stoppingToken);
                    }
                    finally
                    {
                        _dispatchGate.Release();
                    }
                };

                await channel.BasicConsumeAsync(
                    binding.Queue,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                _logger.LogInformation("{Consumer} subscribed queue={Queue}", ConsumerName, binding.Queue);

                while (!stoppingToken.IsCancellationRequested && connection.IsOpen && channel.IsOpen)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Consumer} error; reconnecting", ConsumerName);
            }
            finally
            {
                if (channel is not null)
                {
                    try { await channel.CloseAsync(); } catch { /* ignore */ }
                    await channel.DisposeAsync();
                }

                if (connection is not null)
                {
                    try { await connection.CloseAsync(); } catch { /* ignore */ }
                    await connection.DisposeAsync();
                }
            }

            if (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(ReconnectDelay, stoppingToken);
            }
        }
    }

    private async Task DispatchAsync(IChannel channel, BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        var delivery = new RabbitMqDelivery
        {
            Exchange = ea.Exchange,
            RoutingKey = ea.RoutingKey,
            Body = ea.Body.ToArray(),
            Redelivered = ea.Redelivered,
            DeliveryTag = ea.DeliveryTag
        };

        try
        {
            await HandleAsync(delivery, cancellationToken);
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken);
        }
        catch (Exception ex)
        {
            var attempt = ea.Redelivered ? 2 : 1;
            var requeue = attempt < MaxDeliveryAttempts;
            _logger.LogError(ex, "{Consumer} failed attempt={Attempt} requeue={Requeue}", ConsumerName, attempt, requeue);
            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: requeue, cancellationToken: cancellationToken);
        }
    }

    public override void Dispose()
    {
        _dispatchGate.Dispose();
        base.Dispose();
    }
}
