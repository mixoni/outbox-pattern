
namespace OutboxPattern.Api.Infrastructure;

public interface IMessagePublisher
{
    Task PublishAsync(string type, string payload, CancellationToken ct);
}
