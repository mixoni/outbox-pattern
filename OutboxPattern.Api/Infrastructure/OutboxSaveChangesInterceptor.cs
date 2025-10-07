
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OutboxPattern.Api.Domain;

namespace OutboxPattern.Api.Infrastructure;

public class OutboxSaveChangesInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken ct = default)
    {
        if (eventData.Context is not AppDbContext context)
            return base.SavingChangesAsync(eventData, result, ct);

        var entries = context.ChangeTracker
            .Entries<IHasDomainEvents>()
            .Where(e => e.Entity.DomainEvents.Any())
            .Select(e => e.Entity)
            .ToList();

        foreach (var entity in entries)
        {
            foreach (var @event in entity.DomainEvents)
            {
                var outbox = new OutboxMessage
                {
                    Type = @event.GetType().FullName!,
                    Payload = JsonSerializer.Serialize(@event)
                };
                context.OutboxMessages.Add(outbox);
            }
            entity.ClearDomainEvents();
        }

        return base.SavingChangesAsync(eventData, result, ct);
    }
}
