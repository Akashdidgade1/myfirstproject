using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CafeFlow.Database;
using CafeFlow.Database.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CafeFlow.Api.Controllers;

[ApiController]
[Route("api/qr")]
public sealed class QrOrderingController : ControllerBase
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(2);
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<NotificationHub> _hub;

    public QrOrderingController(ApplicationDbContext db, IHubContext<NotificationHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    [HttpPost("tables/{tableId:guid}/session-token")]
    [Authorize(Roles = "Owner,Manager,Waiter")]
    public async Task<IActionResult> CreateSessionToken(Guid tableId)
    {
        var table = await _db.Tables.FirstOrDefaultAsync(t => t.Id == tableId);
        if (table is null) return NotFound(Error("NOT_FOUND_001", "Table not found"));

        if (!User.IsInRole("Owner") &&
            !string.Equals(User.FindFirstValue("restaurantId"), table.RestaurantId.ToString(), StringComparison.OrdinalIgnoreCase))
            return Forbid();

        var session = await _db.DiningSessions.FirstOrDefaultAsync(s =>
            s.TableId == table.Id && s.Status == SessionStatus.Occupied);
        if (session is null)
            return Conflict(Error("BUSINESS_001", "Open a dining session before creating a QR ordering link"));

        if (User.IsInRole("Waiter") &&
            !string.Equals(User.FindFirstValue(ClaimTypes.NameIdentifier), session.WaiterId.ToString(), StringComparison.OrdinalIgnoreCase))
            return Forbid();

        var now = DateTime.UtcNow;
        var previousTokens = await _db.QrSessions
            .Where(q => q.TableId == table.Id && q.IsActive)
            .ToListAsync();
        foreach (var previousToken in previousTokens)
            previousToken.IsActive = false;

        var token = CreateToken();
        var qrSession = new QrSession
        {
            Token = HashToken(token),
            TableId = table.Id,
            RestaurantId = table.RestaurantId,
            CreatedAt = now,
            Expiry = now.Add(TokenLifetime),
            IsActive = true
        };
        _db.QrSessions.Add(qrSession);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            token,
            tableNumber = table.TableNumber,
            expiresAt = qrSession.Expiry
        });
    }

    [HttpGet("menu")]
    [AllowAnonymous]
    public async Task<IActionResult> GetMenu([FromHeader(Name = "X-QR-Token")] string? token)
    {
        var qrSession = await GetValidSession(token);
        if (qrSession is null) return Unauthorized(Error("AUTH_003", "QR session is invalid or expired"));
        var diningSession = await GetCurrentDiningSession(qrSession.TableId);
        if (diningSession is null ||
            (diningSession.Status != SessionStatus.Occupied &&
             diningSession.Status != SessionStatus.BillingRequested &&
             diningSession.Status != SessionStatus.PaymentPending))
            return Conflict(Error("BUSINESS_001", "The dining session is no longer open"));

        var categories = await _db.MenuCategories.AsNoTracking()
            .Where(c => c.RestaurantId == qrSession.RestaurantId && c.IsActive)
            .Include(c => c.Items.Where(i => i.IsAvailable &&
                                             i.RestaurantId == qrSession.RestaurantId &&
                                             i.Station.IsActive &&
                                             i.Station.RestaurantId == qrSession.RestaurantId))
            .OrderBy(c => c.SortOrder)
            .ToListAsync();

        return Ok(new
        {
            tableNumber = qrSession.Table.TableNumber,
            categories = categories.Select(category => new
            {
                category.Id,
                category.Name,
                category.Description,
                items = category.Items.Select(item => new
                {
                    item.Id,
                    item.Name,
                    item.Description,
                    item.Price,
                    item.ImageUrl
                })
            })
        });
    }

    [HttpGet("session")]
    [AllowAnonymous]
    public async Task<IActionResult> GetSession([FromHeader(Name = "X-QR-Token")] string? token)
    {
        var qrSession = await GetValidSession(token);
        if (qrSession is null) return Unauthorized(Error("AUTH_003", "QR session is invalid or expired"));
        var session = await _db.DiningSessions
            .Include(s => s.Orders)
                .ThenInclude(order => order.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.TableId == qrSession.TableId &&
                (s.Status == SessionStatus.Occupied ||
                 s.Status == SessionStatus.BillingRequested ||
                 s.Status == SessionStatus.PaymentPending));
        if (session is null) return Conflict(Error("BUSINESS_001", "The dining session is no longer open"));

        return Ok(new
        {
            tableNumber = qrSession.Table.TableNumber,
            status = session.Status.ToString(),
            orders = session.Orders.OrderByDescending(order => order.CreatedAt).Select(order => new
            {
                id = order.Id,
                orderNumber = order.OrderNumber,
                status = order.Status.ToString(),
                total = order.Total,
                totalItems = order.Items.Count,
                readyItems = order.Items.Count(item => item.Status == KitchenItemStatus.Ready)
            })
        });
    }

    [HttpPost("orders")]
    [AllowAnonymous]
    public async Task<IActionResult> CreateOrder(
        [FromHeader(Name = "X-QR-Token")] string? token,
        QrCreateOrderRequest request)
    {
        var qrSession = await GetValidSession(token);
        if (qrSession is null) return Unauthorized(Error("AUTH_003", "QR session is invalid or expired"));
        var session = await _db.DiningSessions.FirstOrDefaultAsync(s =>
            s.TableId == qrSession.TableId && s.Status == SessionStatus.Occupied);
        if (session is null)
            return Conflict(Error("BUSINESS_001", "The dining session is not accepting orders"));
        if (request.Items is null || request.Items.Count == 0)
            return BadRequest(Error("VALIDATION_001", "Order must contain at least one item"));
        if (request.Items.Any(item => item.Quantity < 1))
            return BadRequest(Error("VALIDATION_001", "Quantity must be at least one"));

        var menuItems = new List<MenuItem>(request.Items.Count);
        foreach (var itemRequest in request.Items)
        {
            var menuItem = await _db.MenuItems.Include(item => item.Station)
                .FirstOrDefaultAsync(item =>
                    item.Id == itemRequest.MenuItemId &&
                    item.RestaurantId == qrSession.RestaurantId &&
                    item.IsAvailable &&
                    item.Station.IsActive &&
                    item.Station.RestaurantId == qrSession.RestaurantId);
            if (menuItem is null)
                return UnprocessableEntity(Error("BUSINESS_014", "Menu item is unavailable for this restaurant"));
            menuItems.Add(menuItem);
        }

        var order = new Order
        {
            OrderNumber = await CafeFlowSequences.NextOrderNumber(_db),
            RestaurantId = qrSession.RestaurantId,
            SessionId = session.Id,
            CreatedById = session.WaiterId,
            Source = OrderSource.CustomerQR,
            Status = OrderStatus.Submitted,
            SpecialInstructions = request.SpecialInstructions
        };

        for (var index = 0; index < request.Items.Count; index++)
        {
            var itemRequest = request.Items[index];
            var menuItem = menuItems[index];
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

        order.Subtotal = order.Items.Sum(item => item.TotalPrice);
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
            items = order.Items.Select(item => new
            {
                itemId = item.Id,
                menuItemId = item.MenuItemId,
                quantity = item.Quantity,
                stationId = item.StationId
            }),
            timestamp = DateTime.UtcNow
        });

        return Ok(new
        {
            id = order.Id,
            orderNumber = order.OrderNumber,
            status = order.Status.ToString(),
            subtotal = order.Subtotal,
            taxTotal = order.TaxTotal,
            total = order.Total,
            totalItems = order.Items.Count,
            readyItems = order.Items.Count(item => item.Status == KitchenItemStatus.Ready)
        });
    }

    [HttpGet("orders/{orderId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetOrderStatus(
        Guid orderId,
        [FromHeader(Name = "X-QR-Token")] string? token)
    {
        var qrSession = await GetValidSession(token);
        if (qrSession is null) return Unauthorized(Error("AUTH_003", "QR session is invalid or expired"));
        var activeSession = await _db.DiningSessions.FirstOrDefaultAsync(s =>
            s.TableId == qrSession.TableId &&
            (s.Status == SessionStatus.Occupied ||
             s.Status == SessionStatus.BillingRequested ||
             s.Status == SessionStatus.PaymentPending));
        if (activeSession is null) return Conflict(Error("BUSINESS_001", "The dining session is no longer open"));

        var order = await _db.Orders
            .Include(o => o.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId && o.SessionId == activeSession.Id);
        if (order is null) return NotFound();

        return Ok(new
        {
            id = order.Id,
            orderNumber = order.OrderNumber,
            status = order.Status.ToString(),
            total = order.Total,
            totalItems = order.Items.Count,
            readyItems = order.Items.Count(item => item.Status == KitchenItemStatus.Ready)
        });
    }

    [HttpPost("bill-request")]
    [AllowAnonymous]
    public async Task<IActionResult> RequestBill([FromHeader(Name = "X-QR-Token")] string? token)
    {
        var qrSession = await GetValidSession(token);
        if (qrSession is null) return Unauthorized(Error("AUTH_003", "QR session is invalid or expired"));
        var session = await _db.DiningSessions.FirstOrDefaultAsync(s =>
            s.TableId == qrSession.TableId && s.Status == SessionStatus.Occupied);
        if (session is null) return Conflict(Error("BUSINESS_001", "The dining session is not open"));
        if (!await _db.Orders.AnyAsync(o => o.SessionId == session.Id && o.Status != OrderStatus.Cancelled))
            return UnprocessableEntity(Error("BUSINESS_013", "Session has no billable orders"));

        session.Status = SessionStatus.BillingRequested;
        await _db.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("BillRequested", new
        {
            sessionId = session.Id,
            tableId = session.TableId,
            tableNumber = qrSession.Table.TableNumber,
            timestamp = DateTime.UtcNow
        });
        return Ok(new { success = true, sessionId = session.Id, status = session.Status.ToString() });
    }

    private async Task<QrSession?> GetValidSession(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var tokenHash = HashToken(token);
        return await _db.QrSessions.AsNoTracking().Include(q => q.Table)
            .FirstOrDefaultAsync(q => q.Token == tokenHash && q.IsActive && q.Expiry > DateTime.UtcNow);
    }

    private Task<DiningSession?> GetCurrentDiningSession(Guid tableId) =>
        _db.DiningSessions.FirstOrDefaultAsync(s =>
            s.TableId == tableId &&
            (s.Status == SessionStatus.Occupied ||
             s.Status == SessionStatus.BillingRequested ||
             s.Status == SessionStatus.PaymentPending));

    private static string CreateToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static object Error(string code, string message) =>
        new { error = new { code, message } };
}

public sealed record QrCreateOrderRequest(List<OrderItemRequest> Items, string? SpecialInstructions);
