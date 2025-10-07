
using Microsoft.EntityFrameworkCore;
using OutboxPattern.Api.Domain;

namespace OutboxPattern.Api.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Order>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.CustomerName).HasMaxLength(200);
            e.Property(x => x.Total).HasPrecision(18, 2);
        });

        b.Entity<OutboxMessage>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.ProcessedOnUtc);
            e.Property(x => x.Type).HasMaxLength(400);
        });

        b.Entity<ProcessedMessage>(e =>
        {
            e.HasKey(x => new { x.MessageId, x.Consumer });
            e.Property(x => x.Consumer).HasMaxLength(400);
        });
        
        b.Entity<OrderReadModel>(e =>
        {
            e.HasKey(x => x.OrderId);
            e.Property(x => x.CustomerName).HasMaxLength(200);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.ToTable("OrderReadModel");
        });
    }
}
