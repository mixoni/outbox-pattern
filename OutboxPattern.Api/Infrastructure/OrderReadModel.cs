namespace OutboxPattern.Api.Infrastructure;

public class OrderReadModel
{
    public Guid OrderId { get; set; }
    public string CustomerName { get; set; } = default!;
    public decimal Total { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public DateTime LastUpdatedOnUtc { get; set; } = DateTime.UtcNow;
}
