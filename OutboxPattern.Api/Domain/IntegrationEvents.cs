
namespace OutboxPattern.Api.Domain;

public record OrderCreatedIntegrationEvent(
    Guid OrderId,
    string CustomerName,
    decimal Total,
    DateTime CreatedOnUtc,
    Guid CorrelationId
);
