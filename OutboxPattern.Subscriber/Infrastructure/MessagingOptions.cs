
namespace OutboxPattern.Subscriber.Infrastructure;

public class MessagingOptions
{
    public string Provider { get; set; } = "RabbitMQ";
    public RabbitMqOptions RabbitMQ { get; set; } = new();
    public ServiceBusOptions ServiceBus { get; set; } = new();
}

public class RabbitMqOptions
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string Exchange { get; set; } = "outboxpattern.events";
    public string QueueName { get; set; } = "outboxpattern.subscriber";
    public string BindingKey { get; set; } = "#";
    public ushort PrefetchCount { get; set; } = 50;
}

public class ServiceBusOptions
{
    public string ConnectionString { get; set; } = "";
    public string TopicName { get; set; } = "outboxpattern-events";
    public string SubscriptionName { get; set; } = "outboxpattern-subscriber";
    public int MaxConcurrentCalls { get; set; } = 8;
}
