
namespace OutboxPattern.Api.Infrastructure;

public class MessagingOptions
{
    public string Provider { get; set; } = "Noop";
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
    public string ExchangeType { get; set; } = "topic";
    public bool DurableExchange { get; set; } = true;
}

public class ServiceBusOptions
{
    public string ConnectionString { get; set; } = "";
    public string TopicName { get; set; } = "outboxpattern-events";
}
