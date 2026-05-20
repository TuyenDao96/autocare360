using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using GarageManagement.Domain.Exceptions;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/invoices")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public InvoicesController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] InvoiceStatus? status, [FromQuery] string? cursor, [FromQuery] int limit = 20)
    {
        var query = _db.Invoices
            .Include(i => i.RepairOrder).ThenInclude(r => r.Customer)
            .Where(i => i.TenantId == _tenantContext.TenantId);

        if (status.HasValue) query = query.Where(i => i.Status == status.Value);

        if (!string.IsNullOrEmpty(cursor) && Guid.TryParse(cursor, out var cursorId))
            query = query.Where(i => i.Id.CompareTo(cursorId) > 0);

        var invoices = await query.OrderByDescending(i => i.CreatedAt).Take(limit + 1).ToListAsync();
        var hasMore = invoices.Count > limit;
        if (hasMore) invoices = invoices.Take(limit).ToList();

        return Ok(new { data = invoices.Select(MapToDto), nextCursor = hasMore ? invoices.Last().Id.ToString() : null });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var invoice = await _db.Invoices
            .Include(i => i.RepairOrder).ThenInclude(r => r.Customer)
            .Include(i => i.RepairOrder).ThenInclude(r => r.Vehicle)
            .Include(i => i.RepairOrder).ThenInclude(r => r.Items)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id && i.TenantId == _tenantContext.TenantId);

        if (invoice == null) throw new NotFoundException("Invoice not found.");
        return Ok(MapToDetailDto(invoice));
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BranchManager,Accountant")]
    public async Task<IActionResult> Generate([FromBody] GenerateInvoiceRequest request)
    {
        var order = await _db.RepairOrders
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == request.RepairOrderId && r.TenantId == _tenantContext.TenantId);

        if (order == null) throw new NotFoundException("Repair order not found.");

        if (await _db.Invoices.AnyAsync(i => i.RepairOrderId == request.RepairOrderId))
            throw new ConflictException("Invoice already exists for this repair order.");

        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpper()}";

        var invoice = new Invoice
        {
            TenantId = _tenantContext.TenantId,
            RepairOrderId = request.RepairOrderId,
            InvoiceNumber = invoiceNumber,
            TotalAmount = order.Items.Sum(i => i.TotalPrice),
            Status = InvoiceStatus.Draft
        };

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = invoice.Id }, MapToDto(invoice));
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Roles = "SuperAdmin,BranchManager,Accountant")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateInvoiceStatusRequest request)
    {
        var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == id && i.TenantId == _tenantContext.TenantId);
        if (invoice == null) throw new NotFoundException("Invoice not found.");

        invoice.Status = request.Status;
        if (request.Status == InvoiceStatus.Issued)
            invoice.IssuedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(MapToDto(invoice));
    }

    [HttpPost("{id:guid}/payments")]
    [Authorize(Roles = "SuperAdmin,BranchManager,Accountant")]
    public async Task<IActionResult> RecordPayment(Guid id, [FromBody] RecordPaymentRequest request)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id && i.TenantId == _tenantContext.TenantId);

        if (invoice == null) throw new NotFoundException("Invoice not found.");

        var paidSoFar = invoice.Payments.Sum(p => p.Amount);
        var remaining = invoice.TotalAmount - paidSoFar;

        if (request.Amount > remaining)
            throw new Domain.Exceptions.ValidationException("Payment exceeds remaining balance.");

        var payment = new Payment
        {
            InvoiceId = id,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            PaidAt = DateTime.UtcNow,
            Notes = request.Notes
        };

        _db.Payments.Add(payment);

        var newPaid = paidSoFar + request.Amount;
        invoice.Status = newPaid >= invoice.TotalAmount ? InvoiceStatus.Paid : InvoiceStatus.Partial;

        await _db.SaveChangesAsync();
        return Ok(new { payment.Id, payment.Amount, payment.PaymentMethod, invoice.Status, RemainingBalance = invoice.TotalAmount - newPaid });
    }

    [HttpGet("{id:guid}/print")]
    public async Task<IActionResult> Print(Guid id)
    {
        var invoice = await _db.Invoices
            .Include(i => i.RepairOrder).ThenInclude(r => r.Customer)
            .Include(i => i.RepairOrder).ThenInclude(r => r.Vehicle)
            .Include(i => i.RepairOrder).ThenInclude(r => r.Items).ThenInclude(item => item.Part)
            .Include(i => i.Payments)
            .Include(i => i.Tenant)
            .FirstOrDefaultAsync(i => i.Id == id && i.TenantId == _tenantContext.TenantId);

        if (invoice == null) throw new NotFoundException("Invoice not found.");

        var html = GeneratePrintHtml(invoice);
        return Content(html, "text/html");
    }

    private static string GeneratePrintHtml(Invoice invoice)
    {
        var items = string.Join("", invoice.RepairOrder.Items.Select(i =>
            $"<tr><td>{i.Description}</td><td>{i.Type}</td><td>{i.Quantity}</td><td>{i.UnitPrice:N0}</td><td>{i.TotalPrice:N0}</td></tr>"));

        var primaryColor = invoice.Tenant?.PrimaryColor ?? "#1890ff";
        var tenantName = invoice.Tenant?.Name ?? "Garage";
        var invoiceDate = invoice.IssuedAt?.ToString("dd/MM/yyyy") ?? DateTime.UtcNow.ToString("dd/MM/yyyy");
        var paidAmount = invoice.Payments.Sum(p => p.Amount);
        var remaining = invoice.TotalAmount - paidAmount;

        return "<!DOCTYPE html><html><head><meta charset=\"utf-8\">" +
            $"<title>Invoice {invoice.InvoiceNumber}</title>" +
            "<style>" +
            "body { font-family: Arial, sans-serif; margin: 20px; }" +
            ".header { text-align: center; margin-bottom: 20px; }" +
            "table { width: 100%; border-collapse: collapse; }" +
            "th, td { border: 1px solid #ddd; padding: 8px; text-align: left; }" +
            $"th {{ background-color: {primaryColor}; color: white; }}" +
            ".total { font-weight: bold; font-size: 1.2em; }" +
            "@media print { .no-print { display: none; } }" +
            "</style></head><body>" +
            $"<div class=\"header\"><h1>{tenantName}</h1><h2>INVOICE</h2>" +
            $"<p>Invoice #: {invoice.InvoiceNumber}</p><p>Date: {invoiceDate}</p></div>" +
            $"<div><p><strong>Customer:</strong> {invoice.RepairOrder.Customer?.FullName}</p>" +
            $"<p><strong>Phone:</strong> {invoice.RepairOrder.Customer?.Phone}</p>" +
            $"<p><strong>Vehicle:</strong> {invoice.RepairOrder.Vehicle?.PlateNumber} - {invoice.RepairOrder.Vehicle?.Make} {invoice.RepairOrder.Vehicle?.Model} ({invoice.RepairOrder.Vehicle?.Year})</p></div>" +
            "<table><thead><tr><th>Description</th><th>Type</th><th>Qty</th><th>Unit Price</th><th>Total</th></tr></thead>" +
            $"<tbody>{items}</tbody></table>" +
            $"<div class=\"total\"><p>Total Amount: {invoice.TotalAmount:N0} VND</p>" +
            $"<p>Paid: {paidAmount:N0} VND</p>" +
            $"<p>Remaining: {remaining:N0} VND</p>" +
            $"<p>Status: {invoice.Status}</p></div>" +
            "</body></html>";
    }

    private static object MapToDto(Invoice i) => new
    {
        i.Id,
        i.TenantId,
        i.RepairOrderId,
        i.InvoiceNumber,
        i.TotalAmount,
        Status = i.Status.ToString(),
        i.IssuedAt,
        i.CreatedAt
    };

    private static object MapToDetailDto(Invoice i) => new
    {
        i.Id,
        i.TenantId,
        i.RepairOrderId,
        i.InvoiceNumber,
        i.TotalAmount,
        Status = i.Status.ToString(),
        i.IssuedAt,
        i.CreatedAt,
        PaidAmount = i.Payments.Sum(p => p.Amount),
        RemainingBalance = i.TotalAmount - i.Payments.Sum(p => p.Amount),
        Customer = i.RepairOrder?.Customer != null ? new { i.RepairOrder.Customer.Id, i.RepairOrder.Customer.FullName, i.RepairOrder.Customer.Phone } : null,
        Vehicle = i.RepairOrder?.Vehicle != null ? new { i.RepairOrder.Vehicle.Id, i.RepairOrder.Vehicle.PlateNumber, i.RepairOrder.Vehicle.Make, i.RepairOrder.Vehicle.Model } : null,
        Items = i.RepairOrder?.Items.Select(item => new { item.Description, item.Type, item.Quantity, item.UnitPrice, item.TotalPrice }),
        Payments = i.Payments.Select(p => new { p.Id, p.Amount, p.PaymentMethod, p.PaidAt, p.Notes })
    };
}

[ApiController]
[Route("api/v1/reports")]
[Authorize(Roles = "SuperAdmin,BranchManager,Accountant")]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public ReportsController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet("debts")]
    public async Task<IActionResult> GetDebts()
    {
        var debts = await _db.Invoices
            .Include(i => i.RepairOrder).ThenInclude(r => r.Customer)
            .Include(i => i.Payments)
            .Where(i => i.TenantId == _tenantContext.TenantId
                && (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.Partial))
            .ToListAsync();

        var customerDebts = debts
            .GroupBy(i => i.RepairOrder.Customer)
            .Select(g => new
            {
                CustomerId = g.Key?.Id,
                CustomerName = g.Key?.FullName,
                CustomerPhone = g.Key?.Phone,
                OutstandingBalance = g.Sum(i => i.TotalAmount - i.Payments.Sum(p => p.Amount))
            })
            .Where(d => d.OutstandingBalance > 0)
            .OrderByDescending(d => d.OutstandingBalance)
            .ToList();

        return Ok(customerDebts);
    }
}

public record GenerateInvoiceRequest(Guid RepairOrderId);
public record UpdateInvoiceStatusRequest(InvoiceStatus Status);
public record RecordPaymentRequest(decimal Amount, PaymentMethod PaymentMethod, string? Notes);
