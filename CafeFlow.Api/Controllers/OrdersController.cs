using System.Security.Claims;
using CafeFlow.Database;
using CafeFlow.Database.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CafeFlow.Api.Controllers;

[ApiController]
[Authorize(Policy = "Operations")]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<NotificationHub> _hub;

    public OrdersController(ApplicationDbContext db, IHubContext<NotificationHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    [HttpPost]
    [Authorize(Roles = "Owner,Manager,Waiter,Cashier,CustomerQR")]
    public async Task<IActionResult> Create(CreateOrderRequest request)
    {
        var session = await _db.DiningSessions.Include(s => s.Table)
            .FirstOrDefaultAsync(s => s.Id == request.SessionId);
        if (session is null || session.Status != SessionStatus.Occupied)
            return UnprocessableEntity(Error("BUSINESS_001", "Dining session is not active"));
        if (!CanAccessRestaurant(session.RestaurantId))
            return Forbid();
        if (session.Table.RestaurantId != session.RestaurantId)
            return UnprocessableEntity(Error("BUSINESS_001", "Dining session table does not belong to its restaurant"));
        if (request.Items.Count == 0)
            return BadRequest(Error("VALIDATION_001", "Order must contain at least one item"));

        var creatorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (User.IsInRole("Waiter") && session.WaiterId != creatorId)
            return Forbid();
        var order = new Order
        {
            OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Interlocked.Increment(ref CafeFlowSequences.Order):D4}",
            RestaurantId = session.RestaurantId,
            SessionId = session.Id,
            CreatedById = creatorId,
            Source = request.Source,
            Status = OrderStatus.Draft,
            SpecialInstructions = request.SpecialInstructions
        };
        foreach (var itemRequest in request.Items)
        {
            var menuItem = await _db.MenuItems.Include(m => m.Station)
                .Include(m => m.Category)
                .FirstOrDefaultAsync(m =>
                    m.Id == itemRequest.MenuItemId &&
                    m.RestaurantId == session.RestaurantId &&
                    m.Category.RestaurantId == session.RestaurantId &&
                    m.Category.IsActive &&
                    m.Station.RestaurantId == session.RestaurantId &&
                    m.Station.IsActive &&
                    m.IsAvailable);
            if (menuItem is null || !menuItem.IsAvailable)
                return NotFound(Error("NOT_FOUND_001", "Menu item unavailable"));
            if (itemRequest.Quantity < 1)
                return BadRequest(Error("VALIDATION_001", "Quantity must be at least one"));

            order.Items.Add(new OrderItem
            {
                MenuItemId = menuItem.Id,
                StationId = menuItem.StationId,
                Quantity = itemRequest.Quantity,
                UnitPrice = menuItem.Price,
                TotalPrice = menuItem.Price * itemRequest.Quantity,
                SpecialInstructions = itemRequest.SpecialInstructions
            });
        }
        order.Subtotal = order.Items.Sum(i => i.TotalPrice);
        order.TaxTotal = Math.Round(order.Subtotal * 0.05m, 2);
        order.Total = order.Subtotal + order.TaxTotal - order.DiscountTotal;
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        await _hub.Clients.All.SendAsync("OrderCreated", new
        {
            orderId = order.Id,
            orderNumber = order.OrderNumber,
            sessionId = order.SessionId,
            tableId = session.TableId,
            items = order.Items.Select(i => new
            {
                itemId = i.Id,
                menuItemId = i.MenuItemId,
                quantity = i.Quantity,
                stationId = i.StationId
            }),
            timestamp = DateTime.UtcNow
        });
        return Ok(new
        {
            id = order.Id,
            orderNumber = order.OrderNumber,
            sessionId = order.SessionId,
            source = order.Source.ToString(),
            status = order.Status.ToString(),
            subtotal = order.Subtotal,
            taxTotal = order.TaxTotal,
            total = order.Total
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        return Ok(new
        {
            id = order.Id,
            orderNumber = order.OrderNumber,
            sessionId = order.SessionId,
            source = order.Source.ToString(),
            status = order.Status.ToString(),
            items = order.Items.Select(item => new
            {
                id = item.Id,
                menuItemId = item.MenuItemId,
                quantity = item.Quantity,
                unitPrice = item.UnitPrice,
                totalPrice = item.TotalPrice,
                specialInstructions = item.SpecialInstructions,
                status = item.Status.ToString()
            }),
            subtotal = order.Subtotal,
            taxTotal = order.TaxTotal,
            discountTotal = order.DiscountTotal,
            total = order.Total
        });
    }

    [HttpPut("{id:guid}/submit")]
    [Authorize(Roles = "Owner,Manager,Waiter,Cashier,CustomerQR")]
    public async Task<IActionResult> Submit(Guid id)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order is null) return NotFound();
        if (order.Status != OrderStatus.Draft)
            return UnprocessableEntity(Error("BUSINESS_005", "Only draft orders can be submitted"));

        order.Status = OrderStatus.Submitted;
        await _db.SaveChangesAsync();
        return Ok(new { success = true, orderId = order.Id });
    }

    private static object Error(string code, string message) =>
        new { error = new { code, message } };

    private bool CanAccessRestaurant(Guid restaurantId)
    {
        if (User.IsInRole("Owner")) return true;
        return Guid.TryParse(User.FindFirstValue("restaurantId"), out var userRestaurantId) &&
               userRestaurantId == restaurantId;
    }
}
