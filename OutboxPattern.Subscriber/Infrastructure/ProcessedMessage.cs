
namespace OutboxPattern.Subscriber.Infrastructure;

public class ProcessedMessage
{
    public Guid MessageId { get; init; }
    public string Consumer { get; init; } = default!;
    public DateTime ProcessedOnUtc { get; init; } = DateTime.UtcNow;
}
