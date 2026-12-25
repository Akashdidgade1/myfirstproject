using CafeFlow.Database;
using CafeFlow.Database.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CafeFlow.Api.Controllers;

[ApiController]
[Authorize(Roles = "Owner,Manager,Kitchen")]
[Route("api/kitchen")]
public sealed class KitchenController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<NotificationHub> _hub;

    public KitchenController(ApplicationDbContext db, IHubContext<NotificationHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    [HttpGet("tickets")]
    public async Task<IActionResult> GetTickets()
    {
        var tickets = await _db.OrderItems
            .Include(i => i.Order)
            .Where(i => i.Order.Status == OrderStatus.Submitted ||
                        i.Order.Status == OrderStatus.Accepted ||
                        i.Order.Status == OrderStatus.Preparing)
            .ToListAsync();
        var grouped = tickets.GroupBy(i => new { i.OrderId, i.StationId }).Select(g => new
        {
            ticketId = g.Key.OrderId,
            stationId = g.Key.StationId,
            receivedAt = g.Min(i => i.CreatedAt),
            items = g.Select(i => new
            {
                itemId = i.Id,
                i.MenuItemId,
                i.Quantity,
                i.SpecialInstructions,
                status = i.Status.ToString()
            })
        });
        return Ok(grouped);
    }

    [HttpPut("tickets/{id:guid}/ready")]
    public async Task<IActionResult> MarkReady(Guid id, ReadyRequest request)
    {
        var order = await _db.Orders.Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        var items = order.Items
            .Where(i => request.MarkAllReady || request.ItemIds.Contains(i.Id))
            .ToList();
        if (items.Count == 0) return NotFound();

        foreach (var item in items) item.Status = KitchenItemStatus.Ready;
        if (order.Items.All(i => i.Status == KitchenItemStatus.Ready))
            order.Status = OrderStatus.Ready;
        await _db.SaveChangesAsync();

        await _hub.Clients.All.SendAsync("ItemReady", new
        {
            orderId = id,
            itemIds = items.Select(i => i.Id),
            timestamp = DateTime.UtcNow
        });
        return Ok(new { success = true, orderId = id });
    }
}
