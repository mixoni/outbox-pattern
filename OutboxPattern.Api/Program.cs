
using Microsoft.EntityFrameworkCore;
using OutboxPattern.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<MessagingOptions>(builder.Configuration.GetSection("Messaging"));

builder.Services.AddDbContext<AppDbContext>(opt =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default"));
    opt.AddInterceptors(new OutboxSaveChangesInterceptor());
});

var provider = builder.Configuration["Messaging:Provider"] ?? "Noop";
switch (provider)
{
    case "RabbitMQ":
        builder.Services.AddSingleton<IMessagePublisher, RabbitMqPublisher>();
        break;
    case "ServiceBus":
        builder.Services.AddSingleton<IMessagePublisher, ServiceBusPublisher>();
        break;
    default:
        builder.Services.AddSingleton<IMessagePublisher, NoopPublisher>();
        break;
}

builder.Services.AddHostedService<OutboxDispatcher>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();
