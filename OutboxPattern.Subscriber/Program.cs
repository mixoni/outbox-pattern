
using Microsoft.EntityFrameworkCore;
using OutboxPattern.Subscriber.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<MessagingOptions>()
    .Bind(builder.Configuration.GetSection("Messaging"))
    .ValidateDataAnnotations();

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

var provider = builder.Configuration["Messaging:Provider"] ?? "RabbitMQ";
if (provider == "RabbitMQ")
    builder.Services.AddHostedService<RabbitMqConsumerService>();
else if (provider == "ServiceBus")
    builder.Services.AddHostedService<ServiceBusConsumerService>();
else
    throw new InvalidOperationException("Unsupported provider: " + provider);

var host = builder.Build();
await host.RunAsync();
