
using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace OutboxPattern.Subscriber.Infrastructure;

public class ServiceBusConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ServiceBusConsumerService> _log;
    private readonly ServiceBusOptions _opt;
    private ServiceBusClient? _client;
    private ServiceBusProcessor? _processor;

    public ServiceBusConsumerService(IServiceScopeFactory scopeFactory, IOptions<MessagingOptions> options, ILogger<ServiceBusConsumerService> log)
    {
        _scopeFactory = scopeFactory;
        _log = log;
        _opt = options.Value.ServiceBus;
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        var admin = new ServiceBusAdministrationClient(_opt.ConnectionString);
        if (!await admin.TopicExistsAsync(_opt.TopicName, cancellationToken))
            await admin.CreateTopicAsync(_opt.TopicName, cancellationToken);

        if (!await admin.SubscriptionExistsAsync(_opt.TopicName, _opt.SubscriptionName, cancellationToken))
            await admin.CreateSubscriptionAsync(_opt.TopicName, _opt.SubscriptionName, cancellationToken);

        _client = new ServiceBusClient(_opt.ConnectionString);
        _processor = _client.CreateProcessor(_opt.TopicName, _opt.SubscriptionName, new ServiceBusProcessorOptions
        {
            MaxConcurrentCalls = _opt.MaxConcurrentCalls,
            AutoCompleteMessages = false
        });

        _processor.ProcessMessageAsync += ProcessMessageAsync;
        _processor.ProcessErrorAsync += args =>
        {
            _log.LogError(args.Exception, "Service Bus error: {ErrSource}", args.ErrorSource);
            return Task.CompletedTask;
        };

        await _processor.StartProcessingAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var messageIdStr = args.Message.MessageId ?? Guid.NewGuid().ToString();
        var type = args.Message.Subject ?? (args.Message.ApplicationProperties.TryGetValue("type", out var t) ? t?.ToString() : "UnknownType");
        var consumerName = $"ServiceBus/{type}";
        var messageId = Guid.TryParse(messageIdStr, out var gid) ? gid : Guid.NewGuid();

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var exists = await db.ProcessedMessages.AnyAsync(x => x.MessageId == messageId && x.Consumer == consumerName);
            if (exists)
            {
                await args.CompleteMessageAsync(args.Message);
                return;
            }

            var body = args.Message.Body.ToString();
            _log.LogInformation("Handling {Type}, id={Id}, payloadLen={Len}", type, messageId, body?.Length ?? 0);

            using var tx = await db.Database.BeginTransactionAsync();
            db.Add(new ProcessedMessage { MessageId = messageId, Consumer = consumerName });
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Error handling Service Bus message {MessageId}", messageId);
            await args.AbandonMessageAsync(args.Message);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor != null) await _processor.StopProcessingAsync(cancellationToken);
        if (_processor != null) await _processor.DisposeAsync();
        if (_client != null) await _client.DisposeAsync();
        await base.StopAsync(cancellationToken);
    }
}
