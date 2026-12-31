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
            OrderNumber = await CafeFlowSequences.NextOrderNumber(_db),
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
                .ThenInclude(item => item.StatusHistory)
                    .ThenInclude(history => history.ChangedBy)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();
        if (!CanAccessRestaurant(order.RestaurantId)) return Forbid();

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
                status = item.Status.ToString(),
                statusHistory = item.StatusHistory
                    .OrderBy(history => history.ChangedAt)
                    .Select(history => new
                    {
                        fromStatus = history.FromStatus.ToString(),
                        toStatus = history.ToStatus.ToString(),
                        changedAt = history.ChangedAt,
                        changedById = history.ChangedById,
                        changedByName = history.ChangedBy.Name
                    })
            }),
            subtotal = order.Subtotal,
            taxTotal = order.TaxTotal,
            discountTotal = order.DiscountTotal,
            total = order.Total,
            cancelledAt = order.CancelledAt,
            cancelledById = order.CancelledById,
            cancellationReason = order.CancellationReason
        });
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "Owner,Manager")]
    public async Task<IActionResult> Cancel(Guid id, CancelOrderRequest request)
    {
        var order = await _db.Orders
            .Include(candidate => candidate.Session)
                .ThenInclude(session => session.Invoices)
            .FirstOrDefaultAsync(candidate => candidate.Id == id);
        if (order is null) return NotFound();
        if (!CanAccessRestaurant(order.RestaurantId))
            return Forbid();
        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(Error("VALIDATION_001", "A cancellation reason is required"));
        if (order.Status is not (OrderStatus.Draft or OrderStatus.Submitted or OrderStatus.Accepted))
            return UnprocessableEntity(Error("BUSINESS_003", "Order cannot be cancelled in its current state"));
        if (order.Session.Invoices.Count != 0)
            return UnprocessableEntity(Error("BUSINESS_003", "Orders cannot be cancelled after an invoice is generated"));
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            return Unauthorized();

        var cancelledAt = DateTime.UtcNow;
        order.Status = OrderStatus.Cancelled;
        order.CancelledAt = cancelledAt;
        order.CancelledById = actorId;
        order.CancellationReason = request.Reason.Trim();
        order.UpdatedAt = cancelledAt;
        await _db.SaveChangesAsync();

        await _hub.Clients.Group($"restaurant:{order.RestaurantId}").SendAsync("OrderCancelled", new
        {
            orderId = order.Id,
            orderNumber = order.OrderNumber,
            reason = order.CancellationReason,
            cancelledById = actorId,
            timestamp = cancelledAt
        });

        return Ok(new
        {
            orderId = order.Id,
            status = order.Status.ToString(),
            cancelledAt = order.CancelledAt,
            cancelledById = order.CancelledById,
            cancellationReason = order.CancellationReason
        });
    }

    [HttpPut("{orderId:guid}/items/{itemId:guid}/serve")]
    [Authorize(Roles = "Owner,Manager,Waiter")]
    public async Task<IActionResult> ServeItem(Guid orderId, Guid itemId)
    {
        var order = await _db.Orders
            .Include(o => o.Session)
                .ThenInclude(session => session.Table)
            .Include(o => o.Items)
                .ThenInclude(item => item.StatusHistory)
                    .ThenInclude(history => history.ChangedBy)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null) return NotFound();
        if (!CanAccessRestaurant(order.RestaurantId))
            return Forbid();
        if (order.Session.RestaurantId != order.RestaurantId ||
            order.Session.Table.RestaurantId != order.RestaurantId)
            return UnprocessableEntity(Error("BUSINESS_001", "Order session is inconsistent with its restaurant"));
        if (User.IsInRole("Waiter") &&
            !string.Equals(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                order.Session.WaiterId.ToString(),
                StringComparison.OrdinalIgnoreCase))
            return Forbid();
        if (order.Status is not (OrderStatus.Ready or OrderStatus.Served))
            return UnprocessableEntity(Error("BUSINESS_005", "Only kitchen-ready orders can be served"));

        var item = order.Items.FirstOrDefault(candidate => candidate.Id == itemId);
        if (item is null) return NotFound();
        if (item.Status != KitchenItemStatus.Ready)
            return UnprocessableEntity(Error("BUSINESS_005", "Only ready items can be served"));
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            return Unauthorized();

        var changedAt = DateTime.UtcNow;
        item.Status = KitchenItemStatus.Served;
        item.UpdatedAt = changedAt;
        var statusHistory = new OrderItemStatusHistory
        {
            OrderItemId = item.Id,
            FromStatus = KitchenItemStatus.Ready,
            ToStatus = KitchenItemStatus.Served,
            ChangedById = actorId,
            ChangedAt = changedAt
        };
        item.StatusHistory.Add(statusHistory);
        _db.OrderItemStatusHistories.Add(statusHistory);
        if (order.Items.All(orderItem => orderItem.Status == KitchenItemStatus.Served))
            order.Status = OrderStatus.Served;
        order.UpdatedAt = changedAt;
        await _db.SaveChangesAsync();

        await _hub.Clients.All.SendAsync("ItemServed", new
        {
            orderId = order.Id,
            itemId = item.Id,
            orderStatus = order.Status.ToString(),
            changedById = actorId,
            timestamp = changedAt
        });

        return Ok(new
        {
            orderId = order.Id,
            itemId = item.Id,
            status = item.Status.ToString(),
            orderStatus = order.Status.ToString(),
            statusHistory = item.StatusHistory
                .OrderBy(history => history.ChangedAt)
                .Select(history => new
                {
                    fromStatus = history.FromStatus.ToString(),
                    toStatus = history.ToStatus.ToString(),
                    changedAt = history.ChangedAt,
                    changedById = history.ChangedById
                })
        });
    }

    [HttpPut("{id:guid}/submit")]
    [Authorize(Roles = "Owner,Manager,Waiter,Cashier,CustomerQR")]
    public async Task<IActionResult> Submit(Guid id)
    {
        var order = await _db.Orders
            .Include(candidate => candidate.Items)
                .ThenInclude(item => item.Station)
            .Include(candidate => candidate.Items)
                .ThenInclude(item => item.MenuItem)
            .FirstOrDefaultAsync(candidate => candidate.Id == id);
        if (order is null) return NotFound();
        if (!CanAccessRestaurant(order.RestaurantId))
            return Forbid();
        if (order.Items.Count == 0)
            return UnprocessableEntity(Error("BUSINESS_001", "Order must contain at least one item"));
        if (order.Items.Any(item =>
            item.Station.RestaurantId != order.RestaurantId ||
            item.MenuItem.RestaurantId != order.RestaurantId ||
            !item.Station.IsActive))
            return UnprocessableEntity(Error("BUSINESS_001", "Order station routing is inactive or inconsistent"));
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
