
namespace OutboxPattern.Api.Infrastructure;

public class OutboxMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
    public string Type { get; init; } = default!;
    public string Payload { get; init; } = default!;
    public DateTime? ProcessedOnUtc { get; set; }
    public string? Error { get; set; }
    public int Attempts { get; set; }
}
