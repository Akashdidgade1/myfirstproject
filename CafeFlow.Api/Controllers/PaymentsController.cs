using System.Security.Claims;
using CafeFlow.Database;
using CafeFlow.Database.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeFlow.Api.Controllers;

[ApiController]
[Authorize(Roles = "Owner,Manager,Cashier")]
[Route("api/payments")]
public sealed class PaymentsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public PaymentsController(ApplicationDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Create(CreatePaymentRequest request)
    {
        var invoice = await _db.Invoices.FindAsync(request.InvoiceId);
        if (invoice is null) return NotFound();
        var paid = await _db.Payments
            .Where(p => p.InvoiceId == invoice.Id && p.Status == PaymentStatus.Completed)
            .SumAsync(p => p.Amount);
        if (request.Amount <= 0 || paid + request.Amount > invoice.Total)
            return UnprocessableEntity(Error("BUSINESS_008", "Payment amount exceeds invoice balance"));

        var processorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var payment = new Payment
        {
            InvoiceId = invoice.Id,
            PaymentNumber = $"PAY-{DateTime.UtcNow:yyyyMMdd}-{Interlocked.Increment(ref CafeFlowSequences.Payment):D4}",
            Method = request.Method,
            Status = PaymentStatus.Completed,
            Amount = request.Amount,
            ReferenceNumber = request.ReferenceNumber,
            CardLastFour = request.CardLastFour,
            UpiTransactionId = request.UpiTransactionId,
            ProcessedById = processorId,
            VerifiedAt = DateTime.UtcNow,
            VerifiedById = processorId
        };
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();

        var totalPaid = await _db.Payments
            .Where(p => p.InvoiceId == invoice.Id && p.Status == PaymentStatus.Completed)
            .SumAsync(p => p.Amount);
        if (totalPaid >= invoice.Total)
        {
            invoice.Status = "Paid";
            var session = await _db.DiningSessions.FindAsync(invoice.SessionId);
            if (session is not null) session.Status = SessionStatus.PaymentPending;
            await _db.SaveChangesAsync();
        }
        return Ok(new
        {
            paymentId = payment.Id,
            paymentNumber = payment.PaymentNumber,
            status = payment.Status.ToString(),
            amount = payment.Amount
        });
    }

    private static object Error(string code, string message) =>
        new { error = new { code, message } };
}
