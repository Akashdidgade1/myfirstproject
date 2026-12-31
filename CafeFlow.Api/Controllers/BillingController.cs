using System.Security.Claims;
using System.Data;
using CafeFlow.Database;
using CafeFlow.Database.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeFlow.Api.Controllers;

[ApiController]
[Authorize(Roles = "Owner,Manager,Waiter,Cashier")]
[Route("api/billing")]
public sealed class BillingController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public BillingController(ApplicationDbContext db) => _db = db;

    [HttpGet("sessions")]
    public async Task<IActionResult> GetBillableSessions()
    {
        var query = _db.DiningSessions
            .AsNoTracking()
            .Include(s => s.Table)
            .Include(s => s.Invoices)
            .Where(s => s.Status != SessionStatus.Closed &&
                        s.Orders.Any(o => o.Status != OrderStatus.Cancelled));
        if (!User.IsInRole("Owner"))
        {
            if (!Guid.TryParse(User.FindFirstValue("restaurantId"), out var restaurantId))
                return Forbid();
            query = query.Where(session => session.RestaurantId == restaurantId);
        }
        var sessions = await query.OrderBy(s => s.StartedAt).ToListAsync();

        return Ok(sessions.Select(session =>
        {
            var invoice = session.Invoices.FirstOrDefault();
            return new
            {
                id = session.Id,
                tableNumber = session.Table.TableNumber,
                status = session.Status.ToString(),
                invoice = invoice is null ? null : new
                {
                    invoiceId = invoice.Id,
                    invoiceNumber = invoice.InvoiceNumber,
                    invoice.Subtotal,
                    invoice.TaxTotal,
                    invoice.DiscountTotal,
                    invoice.Total,
                    invoice.Status
                }
            };
        }));
    }

    [HttpPost("invoice")]
    public async Task<IActionResult> CreateInvoice(CreateInvoiceRequest request)
    {
        var gate = CafeFlowConcurrency.ForSession(request.SessionId);
        await gate.WaitAsync();
        try
        {
            if (_db.Database.IsInMemory())
            {
                return await CreateInvoiceCore(request);
            }

            var strategy = _db.Database.CreateExecutionStrategy();
            var created = await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var result = await CreateInvoiceCore(request);
                if (result is OkObjectResult) await transaction.CommitAsync();
                else await transaction.RollbackAsync();
                return result;
            });
            return created;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<IActionResult> CreateInvoiceCore(CreateInvoiceRequest request)
    {
        var session = await _db.DiningSessions.Include(s => s.Orders).ThenInclude(o => o.Items)
            .FirstOrDefaultAsync(s => s.Id == request.SessionId);
        if (session is null) return NotFound();
        if (!CanAccessRestaurant(session.RestaurantId)) return Forbid();
        if (!session.Orders.Any(o => o.Status != OrderStatus.Cancelled))
            return UnprocessableEntity(Error("BUSINESS_013", "Session has no billable orders"));
        if (await _db.Invoices.AnyAsync(i => i.SessionId == session.Id))
            return Conflict(Error("CONFLICT_001", "Invoice already exists for this session"));

        var subtotal = session.Orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.Subtotal);
        var tax = session.Orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TaxTotal);
        var discount = request.Discounts.Sum(d => d.Amount);
        if (discount > subtotal)
            return UnprocessableEntity(Error("BUSINESS_018", "Discount cannot exceed subtotal"));

        var invoice = new Invoice
        {
            SessionId = session.Id,
            InvoiceNumber = await CafeFlowSequences.NextInvoiceNumber(_db),
            Subtotal = subtotal,
            TaxTotal = tax,
            DiscountTotal = discount,
            Total = subtotal + tax - discount,
            Status = "Generated",
            GeneratedById = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)
        };
        session.Status = SessionStatus.BillingRequested;
        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();
        return Ok(new
        {
            invoiceId = invoice.Id,
            invoiceNumber = invoice.InvoiceNumber,
            invoice.Subtotal,
            invoice.TaxTotal,
            invoice.DiscountTotal,
            invoice.Total
        });
    }

    private bool CanAccessRestaurant(Guid restaurantId)
    {
        if (User.IsInRole("Owner")) return true;
        return Guid.TryParse(User.FindFirstValue("restaurantId"), out var userRestaurantId) &&
               userRestaurantId == restaurantId;
    }

    private static object Error(string code, string message) =>
        new { error = new { code, message } };
}
