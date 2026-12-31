using System.Security.Claims;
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
        var query = _db.OrderItems
            .Include(i => i.Order)
            .Include(i => i.Station)
            .Include(i => i.MenuItem)
            .Where(i => i.Order.Status == OrderStatus.Submitted ||
                        i.Order.Status == OrderStatus.Accepted ||
                        i.Order.Status == OrderStatus.Preparing)
            .Where(i => i.Status == KitchenItemStatus.Pending ||
                        i.Status == KitchenItemStatus.Preparing)
            .Where(i => i.Station.IsActive &&
                        i.Station.RestaurantId == i.Order.RestaurantId &&
                        i.MenuItem.RestaurantId == i.Order.RestaurantId);
        if (!User.IsInRole("Owner"))
        {
            if (!Guid.TryParse(User.FindFirstValue("restaurantId"), out var restaurantId))
                return Forbid();
            query = query.Where(i => i.Order.RestaurantId == restaurantId);
        }
        var tickets = await query.ToListAsync();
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
        var order = await _db.Orders
            .Include(o => o.Items)
                .ThenInclude(item => item.Station)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();
        if (!CanAccessRestaurant(order.RestaurantId))
            return Forbid();
        if (order.Items.Any(item =>
            item.Station.RestaurantId != order.RestaurantId ||
            !item.Station.IsActive))
            return UnprocessableEntity(new
            {
                error = new { code = "BUSINESS_001", message = "Order contains an inactive or cross-restaurant kitchen station" }
            });
        if (order.Status is not (OrderStatus.Submitted or OrderStatus.Accepted or OrderStatus.Preparing))
            return UnprocessableEntity(new
            {
                error = new { code = "BUSINESS_005", message = "Only active kitchen orders can be marked ready" }
            });

        var items = order.Items
            .Where(i => request.MarkAllReady || request.ItemIds.Contains(i.Id))
            .ToList();
        if (items.Count == 0) return NotFound();
        if (items.Any(item => item.Status is not (KitchenItemStatus.Pending or KitchenItemStatus.Preparing)))
            return UnprocessableEntity(new
            {
                error = new { code = "BUSINESS_005", message = "Only pending or preparing items can be marked ready" }
            });
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            return Unauthorized();

        var changedAt = DateTime.UtcNow;
        foreach (var item in items)
        {
            var previousStatus = item.Status;
            item.Status = KitchenItemStatus.Ready;
            item.UpdatedAt = changedAt;
            _db.OrderItemStatusHistories.Add(new OrderItemStatusHistory
            {
                OrderItemId = item.Id,
                FromStatus = previousStatus,
                ToStatus = item.Status,
                ChangedById = actorId,
                ChangedAt = changedAt
            });
        }
        if (order.Items.All(i => i.Status == KitchenItemStatus.Ready))
            order.Status = OrderStatus.Ready;
        else if (order.Items.Any(i => i.Status == KitchenItemStatus.Ready))
            order.Status = OrderStatus.Preparing;
        order.UpdatedAt = changedAt;
        await _db.SaveChangesAsync();

        await _hub.Clients.All.SendAsync("ItemReady", new
        {
            orderId = id,
            itemIds = items.Select(i => i.Id),
            timestamp = DateTime.UtcNow
        });
        return Ok(new { success = true, orderId = id });
    }

    private bool CanAccessRestaurant(Guid restaurantId)
    {
        if (User.IsInRole("Owner")) return true;
        return Guid.TryParse(User.FindFirstValue("restaurantId"), out var userRestaurantId) &&
               userRestaurantId == restaurantId;
    }
}
