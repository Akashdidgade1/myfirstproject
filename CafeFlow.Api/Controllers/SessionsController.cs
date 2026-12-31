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
[Route("api/sessions")]
public sealed class SessionsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<NotificationHub> _hub;

    public SessionsController(ApplicationDbContext db, IHubContext<NotificationHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    [HttpPost]
    [Authorize(Roles = "Owner,Manager,Waiter")]
    public async Task<IActionResult> Create(CreateSessionRequest request)
    {
        var table = await _db.Tables.FindAsync(request.TableId);
        var waiter = await _db.Users.FindAsync(request.WaiterId);
        if (table is null || waiter is null)
            return NotFound(Error("NOT_FOUND_001", "Table or waiter not found"));
        if (!CanAccessRestaurant(table.RestaurantId))
            return Forbid();
        if (!waiter.IsActive ||
            waiter.RestaurantId != table.RestaurantId ||
            waiter.Role is not (UserRole.Owner or UserRole.Waiter))
            return BadRequest(Error("VALIDATION_001", "Waiter must be an active staff member of the table's restaurant"));
        if (User.IsInRole("Waiter") &&
            !string.Equals(User.FindFirstValue(ClaimTypes.NameIdentifier), waiter.Id.ToString(), StringComparison.OrdinalIgnoreCase))
            return Forbid();
        if (await _db.DiningSessions.AnyAsync(s => s.TableId == table.Id && s.Status != SessionStatus.Closed))
            return Conflict(Error("CONFLICT_001", "Table already has an active session"));

        var session = new DiningSession
        {
            RestaurantId = table.RestaurantId,
            TableId = table.Id,
            WaiterId = waiter.Id,
            Status = SessionStatus.Occupied
        };
        table.Status = TableStatus.Occupied;
        _db.DiningSessions.Add(session);
        await _db.SaveChangesAsync();

        await _hub.Clients.All.SendAsync("TableStatusChanged", new
        {
            tableId = table.Id,
            tableNumber = table.TableNumber,
            oldStatus = "Available",
            newStatus = "Occupied",
            timestamp = DateTime.UtcNow
        });
        return Ok(new
        {
            id = session.Id,
            tableId = session.TableId,
            waiterId = session.WaiterId,
            status = session.Status.ToString(),
            startedAt = session.StartedAt
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var session = await _db.DiningSessions.FindAsync(id);
        if (session is null) return NotFound();
        if (!CanAccessRestaurant(session.RestaurantId)) return Forbid();
        return Ok(session);
    }

    [HttpPut("{id:guid}/close")]
    [Authorize(Roles = "Owner,Manager,Cashier")]
    public async Task<IActionResult> Close(Guid id)
    {
        var session = await _db.DiningSessions.Include(s => s.Table).Include(s => s.Invoices)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (session is null) return NotFound();
        if (!CanAccessRestaurant(session.RestaurantId)) return Forbid();
        if (!session.Invoices.Any(i => i.Status == "Paid"))
            return UnprocessableEntity(Error("BUSINESS_007", "Session can only close after payment is complete"));

        session.Status = SessionStatus.Closed;
        session.ClosedAt = DateTime.UtcNow;
        session.Table.Status = TableStatus.Available;
        var qrSessions = await _db.QrSessions
            .Where(qr => qr.TableId == session.TableId && qr.IsActive)
            .ToListAsync();
        foreach (var qrSession in qrSessions)
            qrSession.IsActive = false;
        await _db.SaveChangesAsync();
        return Ok(new { success = true, sessionId = session.Id });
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
