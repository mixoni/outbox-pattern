
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OutboxPattern.Subscriber.Infrastructure;

public class RabbitMqConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RabbitMqConsumerService> _log;
    private readonly RabbitMqOptions _opt;
    private IConnection? _conn;
    private IModel? _channel;

    public RabbitMqConsumerService(IServiceScopeFactory scopeFactory, IOptions<MessagingOptions> options, ILogger<RabbitMqConsumerService> log)
    {
        _scopeFactory = scopeFactory;
        _log = log;
        _opt = options.Value.RabbitMQ;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _opt.HostName,
            Port = _opt.Port,
            UserName = _opt.UserName,
            Password = _opt.Password,
            VirtualHost = _opt.VirtualHost,
            DispatchConsumersAsync = true
        };

        _conn = factory.CreateConnection("outboxpattern-sub");
        _channel = _conn.CreateModel();
        _channel.ExchangeDeclare(_opt.Exchange, "topic", durable: true);
        _channel.QueueDeclare(_opt.QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
        _channel.QueueBind(_opt.QueueName, _opt.Exchange, _opt.BindingKey);
        _channel.BasicQos(0, _opt.PrefetchCount, false);

        return base.StartAsync(cancellationToken);
    }

    private async Task OnReceivedAsync(object sender, BasicDeliverEventArgs ea)
    {
        var messageIdStr = ea.BasicProperties?.MessageId;
        if (string.IsNullOrWhiteSpace(messageIdStr))
            messageIdStr = Guid.NewGuid().ToString();

        var messageId = Guid.TryParse(messageIdStr, out var gid) ? gid : Guid.NewGuid();
        var type = ea.BasicProperties?.Type ?? "UnknownType";
        var consumerName = $"RabbitMQ/{type}";

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var exists = await db.ProcessedMessages.AnyAsync(x => x.MessageId == messageId && x.Consumer == consumerName);
            if (exists)
            {
                _channel!.BasicAck(ea.DeliveryTag, false);
                return;
            }

            var payload = Encoding.UTF8.GetString(ea.Body.ToArray());
            _log.LogInformation("Handling {Type}, id={Id}, payloadLen={Len}", type, messageId, payload.Length);

            using var tx = await db.Database.BeginTransactionAsync();
            db.Add(new ProcessedMessage { MessageId = messageId, Consumer = consumerName });
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            _channel!.BasicAck(ea.DeliveryTag, false);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Error handling message {MessageId}", messageId);
            _channel!.BasicNack(ea.DeliveryTag, false, requeue: true);
        }
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_channel is null) throw new InvalidOperationException("Rabbit channel not initialized");

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += OnReceivedAsync;
        _channel.BasicConsume(queue: _opt.QueueName, autoAck: false, consumer: consumer);
        _log.LogInformation("RabbitMQ consumer started on queue {Queue}", _opt.QueueName);

        // 👇 keep the service active until it is stopped
        return Task.Delay(System.Threading.Timeout.Infinite, stoppingToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        try { _channel?.Close(); } catch { }
        try { _conn?.Close(); } catch { }
        _channel?.Dispose();
        _conn?.Dispose();
        return base.StopAsync(cancellationToken);
    }
}
