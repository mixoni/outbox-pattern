
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OutboxPattern.Api.Domain;
using OutboxPattern.Api.Infrastructure;

namespace OutboxPattern.Api.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    public OrdersController(AppDbContext db) => _db = db;

    public record CreateOrderDto(string CustomerName, decimal Total);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderDto dto, CancellationToken ct)
    {
        var order = new Order(dto.CustomerName, dto.Total);
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, new { order.Id });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get([FromRoute] Guid id, CancellationToken ct)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(x => x.Id == id, ct);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpGet("outbox")]
    public async Task<IActionResult> GetOutbox(CancellationToken ct)
    {
        var items = await _db.OutboxMessages
            .OrderByDescending(x => x.OccurredOnUtc)
            .Take(100)
            .ToListAsync(ct);
        return Ok(items);
    }
}
