
using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace OutboxPattern.Api.Infrastructure;

public class RabbitMqPublisher : IMessagePublisher, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly RabbitMqOptions _opt;
    private readonly ILogger<RabbitMqPublisher> _log;

    public RabbitMqPublisher(IOptions<MessagingOptions> options, ILogger<RabbitMqPublisher> log)
    {
        _log = log;
        _opt = options.Value.RabbitMQ;

        var factory = new ConnectionFactory
        {
            HostName = _opt.HostName,
            Port = _opt.Port,
            UserName = _opt.UserName,
            Password = _opt.Password,
            VirtualHost = _opt.VirtualHost,
            DispatchConsumersAsync = true
        };

        _connection = factory.CreateConnection("outboxpattern-pub");
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(exchange: _opt.Exchange,
                                 type: _opt.ExchangeType,
                                 durable: _opt.DurableExchange,
                                 autoDelete: false,
                                 arguments: null);
    }

    public Task PublishAsync(string type, string payload, CancellationToken ct)
    {
        var props = _channel.CreateBasicProperties();
        props.MessageId = Guid.NewGuid().ToString();
        props.Type = type;
        props.ContentType = "application/json";
        props.DeliveryMode = 2;

        var body = Encoding.UTF8.GetBytes(payload);
        var routingKey = type.Replace('.', '/');

        _channel.BasicPublish(exchange: _opt.Exchange,
                              routingKey: routingKey,
                              basicProperties: props,
                              body: body);

        _log.LogInformation("Published to RabbitMQ exchange={Exchange}, routingKey={RoutingKey}, type={Type}",
            _opt.Exchange, routingKey, type);

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        try { _channel?.Close(); } catch {}
        try { _connection?.Close(); } catch {}
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
