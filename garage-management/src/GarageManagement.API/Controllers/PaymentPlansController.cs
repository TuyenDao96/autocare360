using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/payment-plans")]
[Authorize]
public class PaymentPlansController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public PaymentPlansController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetPaymentPlans([FromQuery] Guid? customerId)
    {
        var query = _db.PaymentPlans
            .Include(p => p.Customer)
            .Include(p => p.Invoice)
            .Include(p => p.Installments)
            .AsQueryable();

        if (customerId.HasValue)
            query = query.Where(p => p.CustomerId == customerId.Value);

        var plans = await query
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id,
                p.TotalAmount,
                p.InstallmentCount,
                p.Status,
                Customer = new { p.Customer.FullName, p.Customer.Phone },
                InvoiceNumber = p.Invoice.InvoiceNumber,
                PaidInstallments = p.Installments.Count(i => i.Status == InstallmentStatus.Paid),
                TotalInstallments = p.Installments.Count
            })
            .ToListAsync();

        return Ok(plans);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetPaymentPlan(Guid id)
    {
        var plan = await _db.PaymentPlans
            .Include(p => p.Customer)
            .Include(p => p.Invoice)
            .Include(p => p.Installments)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (plan == null) return NotFound();
        return Ok(plan);
    }

    [HttpPost]
    public async Task<IActionResult> CreatePaymentPlan([FromBody] CreatePaymentPlanRequest request)
    {
        var invoice = await _db.Invoices.FindAsync(request.InvoiceId);
        if (invoice == null) return NotFound(new { error = "Invoice not found." });

        var plan = new PaymentPlan
        {
            TenantId = _tenantContext.TenantId,
            CustomerId = request.CustomerId,
            InvoiceId = request.InvoiceId,
            TotalAmount = request.TotalAmount,
            InstallmentCount = request.InstallmentCount,
            Status = PaymentPlanStatus.Active
        };

        // Generate installments
        var installmentAmount = request.TotalAmount / request.InstallmentCount;
        for (int i = 0; i < request.InstallmentCount; i++)
        {
            plan.Installments.Add(new PaymentPlanInstallment
            {
                DueDate = request.StartDate.AddMonths(i),
                Amount = i == request.InstallmentCount - 1
                    ? request.TotalAmount - (installmentAmount * (request.InstallmentCount - 1)) // last installment gets remainder
                    : installmentAmount,
                Status = InstallmentStatus.Pending
            });
        }

        _db.PaymentPlans.Add(plan);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetPaymentPlan), new { id = plan.Id }, new { plan.Id });
    }

    [HttpPost("{id}/installments/{installmentId}/pay")]
    public async Task<IActionResult> RecordInstallmentPayment(Guid id, Guid installmentId)
    {
        var installment = await _db.PaymentPlanInstallments
            .Include(i => i.PaymentPlan)
            .FirstOrDefaultAsync(i => i.Id == installmentId && i.PaymentPlanId == id);

        if (installment == null) return NotFound();

        installment.Status = InstallmentStatus.Paid;
        installment.PaidAt = DateTime.UtcNow;

        // Check if all installments paid
        var plan = await _db.PaymentPlans
            .Include(p => p.Installments)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (plan != null && plan.Installments.All(i => i.Status == InstallmentStatus.Paid))
            plan.Status = PaymentPlanStatus.Completed;

        await _db.SaveChangesAsync();
        return Ok(new { installment.Id, installment.Status, installment.PaidAt });
    }
}

public record CreatePaymentPlanRequest(Guid CustomerId, Guid InvoiceId, decimal TotalAmount, int InstallmentCount, DateTime StartDate);
