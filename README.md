
# OutboxPattern — Functional Outbox + Inbox Demo (.NET 8)

- `OutboxPattern.Api`: EF Core Transactional Outbox + publisher (RabbitMQ/Azure Service Bus).
- `OutboxPattern.Subscriber`: Inbox (idempotent consumer) for selected broker.

See each project's `appsettings.json` to choose the provider.
