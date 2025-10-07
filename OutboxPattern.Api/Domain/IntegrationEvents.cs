
namespace OutboxPattern.Api.Domain;

public record OrderCreatedIntegrationEvent(Guid OrderId, Guid CorrelationId);
