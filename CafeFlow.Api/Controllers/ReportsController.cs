using CafeFlow.Database;
using CafeFlow.Database.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeFlow.Api.Controllers;

[ApiController]
[Authorize(Policy = "ManagerOrOwner")]
[Route("api/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ReportsController(ApplicationDbContext db) => _db = db;

    [HttpGet("daily-sales")]
    public async Task<IActionResult> DailySales([FromQuery] DateOnly? date)
    {
        var reportDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = reportDate.ToDateTime(TimeOnly.MinValue);
        var end = start.AddDays(1);
        var payments = await _db.Payments
            .Where(p => p.ProcessedAt >= start &&
                        p.ProcessedAt < end &&
                        p.Status == PaymentStatus.Completed)
            .ToListAsync();
        return Ok(new
        {
            date = reportDate,
            totalSales = payments.Sum(p => p.Amount),
            totalOrders = payments.Count,
            averageOrderValue = payments.Count == 0 ? 0 : payments.Average(p => p.Amount),
            paymentBreakdown = payments.GroupBy(p => p.Method).Select(g => new
            {
                method = g.Key.ToString(),
                amount = g.Sum(p => p.Amount),
                count = g.Count()
            })
        });
    }
}
