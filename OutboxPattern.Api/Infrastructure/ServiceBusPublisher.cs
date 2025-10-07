
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Options;

namespace OutboxPattern.Api.Infrastructure;

public class ServiceBusPublisher : IMessagePublisher, IAsyncDisposable
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _sender;
    private readonly ILogger<ServiceBusPublisher> _log;

    public ServiceBusPublisher(IOptions<MessagingOptions> options, ILogger<ServiceBusPublisher> log)
    {
        _log = log;
        var opt = options.Value.ServiceBus;
        _client = new ServiceBusClient(opt.ConnectionString);
        _sender = _client.CreateSender(opt.TopicName);
    }

    public async Task PublishAsync(string type, string payload, CancellationToken ct)
    {
        var msg = new ServiceBusMessage(payload)
        {
            MessageId = Guid.NewGuid().ToString(),
            ContentType = "application/json",
            Subject = type
        };
        msg.ApplicationProperties["type"] = type;
        await _sender.SendMessageAsync(msg, ct);
        _log.LogInformation("Published to Service Bus topic, type={Type}", type);
    }

    public async ValueTask DisposeAsync()
    {
        await _sender.DisposeAsync();
        await _client.DisposeAsync();
    }
}
