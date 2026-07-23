using Microsoft.Extensions.Options;
using Paulo.Shared.Options;
using RabbitMQ.Client;

namespace Paulo.Shared.Messaging;

public interface IRabbitMqConnectionFactory
{
    Task<IConnection> CreateConnectionAsync(CancellationToken cancellationToken = default);
}

public sealed class RabbitMqConnectionFactory(IOptions<RabbitMqOptions> options) : IRabbitMqConnectionFactory
{
    public Task<IConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        var o = options.Value;
        var factory = new ConnectionFactory
        {
            HostName = o.Host,
            Port = o.Port,
            UserName = o.Username,
            Password = o.Password,
            VirtualHost = o.VirtualHost,
            AutomaticRecoveryEnabled = false,
            TopologyRecoveryEnabled = false
        };

        return factory.CreateConnectionAsync(cancellationToken);
    }
}
