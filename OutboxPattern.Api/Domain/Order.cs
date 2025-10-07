
namespace OutboxPattern.Api.Domain;

public class Order : IHasDomainEvents
{
    private Order() { }

    public Order(string customerName, decimal total)
    {
        Id = Guid.NewGuid();
        CustomerName = customerName;
        Total = total;
        CreatedOnUtc = DateTime.UtcNow;

        DomainEvents.Add(new OrderCreatedIntegrationEvent(
            OrderId: Id,
            CustomerName: CustomerName,
            Total: Total,
            CreatedOnUtc: CreatedOnUtc,
            CorrelationId: Guid.NewGuid()
        ));
    }

    public Guid Id { get; private set; }
    public string CustomerName { get; private set; } = default!;
    public decimal Total { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }

    public List<object> DomainEvents { get; } = new();
    public void ClearDomainEvents() => DomainEvents.Clear();
}
