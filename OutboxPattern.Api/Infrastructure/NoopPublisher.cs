
using Microsoft.Extensions.Logging;

namespace OutboxPattern.Api.Infrastructure;

public class NoopPublisher : IMessagePublisher
{
    private readonly ILogger<NoopPublisher> _log;
    public NoopPublisher(ILogger<NoopPublisher> log) => _log = log;

    public Task PublishAsync(string type, string payload, CancellationToken ct)
    {
        _log.LogInformation("Publishing (NOOP) type={Type}, payload={Payload}", type, payload);
        return Task.CompletedTask;
    }
}
