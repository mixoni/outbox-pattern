
using Microsoft.EntityFrameworkCore;

namespace OutboxPattern.Api.Infrastructure;

public class OutboxDispatcher : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<OutboxDispatcher> _log;

    public OutboxDispatcher(IServiceScopeFactory scopeFactory, IMessagePublisher publisher, ILogger<OutboxDispatcher> log)
        => (_scopeFactory, _publisher, _log) = (scopeFactory, publisher, log);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _log.LogInformation("OutboxDispatcher started");
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var batch = await db.OutboxMessages
                    .Where(m => m.ProcessedOnUtc == null && m.Attempts < 10)
                    .OrderBy(m => m.OccurredOnUtc)
                    .Take(50)
                    .ToListAsync(ct);

                foreach (var msg in batch)
                {
                    try
                    {
                        await _publisher.PublishAsync(msg.Type, msg.Payload, ct);
                        msg.ProcessedOnUtc = DateTime.UtcNow;
                        msg.Error = null;
                    }
                    catch (Exception ex)
                    {
                        msg.Attempts++;
                        msg.Error = ex.Message;
                        _log.LogWarning(ex, "Failed to publish message {MessageId} (attempt {Attempts})", msg.Id, msg.Attempts);
                    }
                }

                if (batch.Count > 0)
                    await db.SaveChangesAsync(ct);

                await Task.Delay(TimeSpan.FromMilliseconds(batch.Count == 0 ? 1000 : 100), ct);
            }
            catch (TaskCanceledException) { }
            catch (Exception ex)
            {
                _log.LogError(ex, "Outbox loop error");
                await Task.Delay(TimeSpan.FromSeconds(2), ct);
            }
        }
        _log.LogInformation("OutboxDispatcher stopped");
    }
}
