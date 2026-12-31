using System.Security.Claims;
using System.Data;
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
        var gate = CafeFlowConcurrency.ForInvoice(request.InvoiceId);
        await gate.WaitAsync();
        try
        {
            if (_db.Database.IsInMemory())
                return await CreatePaymentCore(request);

            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var result = await CreatePaymentCore(request);
                if (result is ObjectResult { StatusCode: StatusCodes.Status200OK or StatusCodes.Status202Accepted })
                    await transaction.CommitAsync();
                else await transaction.RollbackAsync();
                return result;
            });
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<IActionResult> CreatePaymentCore(CreatePaymentRequest request)
    {
        var invoice = await _db.Invoices.FindAsync(request.InvoiceId);
        if (invoice is null) return NotFound();
        var invoiceSession = await _db.DiningSessions.FindAsync(invoice.SessionId);
        if (invoiceSession is null) return NotFound();
        if (!CanAccessRestaurant(invoiceSession.RestaurantId)) return Forbid();
        if (request.Amount <= 0)
            return UnprocessableEntity(Error("BUSINESS_008", "Payment amount must be greater than zero"));
        var paid = await _db.Payments
            .Where(p => p.InvoiceId == invoice.Id && p.Status == PaymentStatus.Completed)
            .SumAsync(p => p.Amount);
        if (paid + request.Amount > invoice.Total)
            return UnprocessableEntity(Error("BUSINESS_008", "Payment amount exceeds invoice balance"));
        if (request.Method == PaymentMethod.Split)
            return BadRequest(Error("VALIDATION_001", "Record each part of a split payment separately"));

        var processorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isCashPayment = request.Method == PaymentMethod.Cash;
        var payment = new Payment
        {
            InvoiceId = invoice.Id,
            PaymentNumber = await CafeFlowSequences.NextPaymentNumber(_db),
            Method = request.Method,
            Status = isCashPayment ? PaymentStatus.Completed : PaymentStatus.Pending,
            Amount = request.Amount,
            ReferenceNumber = request.ReferenceNumber,
            CardLastFour = request.CardLastFour,
            UpiTransactionId = request.UpiTransactionId,
            ProcessedById = processorId,
            VerifiedAt = isCashPayment ? DateTime.UtcNow : null,
            VerifiedById = isCashPayment ? processorId : null
        };
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();

        if (!isCashPayment)
        {
            return Accepted(new
            {
                paymentId = payment.Id,
                paymentNumber = payment.PaymentNumber,
                status = payment.Status.ToString(),
                amount = payment.Amount,
                verificationRequired = true,
                message = "External payment provider confirmation is required before this payment can be completed."
            });
        }

        var totalPaid = paid + payment.Amount;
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

    [HttpPost("{paymentId:guid}/refund")]
    public async Task<IActionResult> Refund(Guid paymentId, CreateRefundRequest request)
    {
        var gate = CafeFlowConcurrency.ForInvoice(paymentId);
        await gate.WaitAsync();
        try
        {
            if (_db.Database.IsInMemory())
                return await RefundCore(paymentId, request);

            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var result = await RefundCore(paymentId, request);
                if (result is OkObjectResult) await transaction.CommitAsync();
                else await transaction.RollbackAsync();
                return result;
            });
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<IActionResult> RefundCore(Guid paymentId, CreateRefundRequest request)
    {
        var payment = await _db.Payments
            .Include(candidate => candidate.Invoice)
                .ThenInclude(invoice => invoice.Session)
            .Include(candidate => candidate.Refunds)
            .FirstOrDefaultAsync(candidate => candidate.Id == paymentId);
        if (payment is null) return NotFound();
        if (!CanAccessRestaurant(payment.Invoice.Session.RestaurantId))
            return Forbid();
        if (payment.Status != PaymentStatus.Completed)
            return UnprocessableEntity(Error("BUSINESS_011", "Payment cannot be refunded"));
        if (request.Amount <= 0)
            return UnprocessableEntity(Error("BUSINESS_011", "Refund amount must be greater than zero"));
        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(Error("VALIDATION_001", "A refund reason is required"));

        var refunded = payment.Refunds
            .Where(refund => refund.Status == "Processed")
            .Sum(refund => refund.Amount);
        if (refunded + request.Amount > payment.Amount)
            return UnprocessableEntity(Error("BUSINESS_011", "Refund amount exceeds eligible payment balance"));
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            return Unauthorized();

        var refund = new Refund
        {
            PaymentId = payment.Id,
            Amount = request.Amount,
            Reason = request.Reason.Trim(),
            Status = "Processed",
            AuthorizedAt = DateTime.UtcNow,
            AuthorizedById = actorId,
            ProcessedAt = DateTime.UtcNow,
            ProcessedById = actorId
        };
        _db.Refunds.Add(refund);

        refunded += request.Amount;
        if (refunded >= payment.Amount)
            payment.Status = PaymentStatus.Refunded;

        var session = await _db.DiningSessions.FindAsync(payment.Invoice.SessionId);
        if (session is not null && payment.Status == PaymentStatus.Refunded)
        {
            var invoice = await _db.Invoices
                .Include(candidate => candidate.Payments)
                    .ThenInclude(candidatePayment => candidatePayment.Refunds)
                .FirstOrDefaultAsync(candidate => candidate.Id == payment.InvoiceId);
            if (invoice is not null)
            {
                var netPaid = invoice.Payments
                    .Where(candidate => candidate.Status is PaymentStatus.Completed or PaymentStatus.Refunded)
                    .Sum(candidate => candidate.Amount -
                        candidate.Refunds
                            .Where(refund => refund.Status == "Processed")
                            .Sum(refund => refund.Amount));
                if (netPaid < invoice.Total)
                {
                    invoice.Status = "Generated";
                    session.Status = SessionStatus.BillingRequested;
                }
            }
        }

        await _db.SaveChangesAsync();
        return Ok(new
        {
            refundId = refund.Id,
            status = refund.Status,
            amount = refund.Amount,
            reason = refund.Reason,
            authorizedById = refund.AuthorizedById,
            processedById = refund.ProcessedById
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
