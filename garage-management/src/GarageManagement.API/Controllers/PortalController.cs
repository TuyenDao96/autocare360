using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/portal")]
[Authorize]
public class PortalController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IPdfService _pdfService;

    public PortalController(AppDbContext db, ITenantContext tenantContext, IPdfService pdfService)
    {
        _db = db;
        _tenantContext = tenantContext;
        _pdfService = pdfService;
    }

    private Guid CustomerId
    {
        get
        {
            // For Customer role, the user's ID maps to a customer record via phone
            return _tenantContext.UserId;
        }
    }

    [HttpGet("vehicles")]
    public async Task<IActionResult> GetMyVehicles()
    {
        var userId = _tenantContext.UserId;
        var user = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var customer = await _db.Customers
            .FirstOrDefaultAsync(c => c.Phone == user.Phone);
        if (customer == null) return Ok(new List<object>());

        var vehicles = await _db.Vehicles
            .Where(v => v.CustomerId == customer.Id)
            .Select(v => new
            {
                v.Id,
                v.PlateNumber,
                v.Make,
                v.Model,
                v.Year,
                v.Color,
                v.Vin
            })
            .ToListAsync();

        return Ok(vehicles);
    }

    [HttpGet("vehicles/{id}/repair-history")]
    public async Task<IActionResult> GetVehicleRepairHistory(Guid id)
    {
        var userId = _tenantContext.UserId;
        var user = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == user.Phone);
        if (customer == null) return NotFound();

        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == id && v.CustomerId == customer.Id);
        if (vehicle == null) return NotFound();

        var orders = await _db.RepairOrders
            .Include(r => r.Items)
            .Include(r => r.StatusHistory)
            .Where(r => r.VehicleId == id)
            .OrderByDescending(r => r.ReceivedAt)
            .Select(r => new
            {
                r.Id,
                r.Status,
                r.ReceivedAt,
                r.CompletedAt,
                r.TotalAmount,
                r.Notes,
                ItemCount = r.Items.Count
            })
            .ToListAsync();

        return Ok(orders);
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetMyOrders()
    {
        var userId = _tenantContext.UserId;
        var user = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == user.Phone);
        if (customer == null) return Ok(new List<object>());

        var orders = await _db.RepairOrders
            .Include(r => r.Vehicle)
            .Include(r => r.Branch)
            .Where(r => r.CustomerId == customer.Id)
            .OrderByDescending(r => r.ReceivedAt)
            .Select(r => new
            {
                r.Id,
                r.Status,
                r.ReceivedAt,
                r.CompletedAt,
                r.TotalAmount,
                r.Notes,
                Vehicle = new { r.Vehicle.PlateNumber, r.Vehicle.Make, r.Vehicle.Model },
                Branch = new { r.Branch.Name }
            })
            .ToListAsync();

        return Ok(orders);
    }

    [HttpGet("orders/{id}")]
    public async Task<IActionResult> GetMyOrder(Guid id)
    {
        var userId = _tenantContext.UserId;
        var user = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == user.Phone);
        if (customer == null) return NotFound();

        var order = await _db.RepairOrders
            .Include(r => r.Vehicle)
            .Include(r => r.Branch)
            .Include(r => r.Items)
            .Include(r => r.StatusHistory)
            .FirstOrDefaultAsync(r => r.Id == id && r.CustomerId == customer.Id);

        if (order == null) return NotFound();

        return Ok(new
        {
            order.Id,
            order.Status,
            order.ReceivedAt,
            order.CompletedAt,
            order.TotalAmount,
            order.Notes,
            Vehicle = new { order.Vehicle.PlateNumber, order.Vehicle.Make, order.Vehicle.Model },
            Branch = new { order.Branch.Name, order.Branch.Phone },
            Items = order.Items.Select(i => new { i.Description, i.Type, i.Quantity, i.UnitPrice, i.TotalPrice }),
            StatusHistory = order.StatusHistory.OrderBy(h => h.ChangedAt).Select(h => new { h.FromStatus, h.ToStatus, h.ChangedAt, h.Notes })
        });
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> GetMyInvoices()
    {
        var userId = _tenantContext.UserId;
        var user = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == user.Phone);
        if (customer == null) return Ok(new List<object>());

        var invoices = await _db.Invoices
            .Include(i => i.RepairOrder)
                .ThenInclude(r => r.Vehicle)
            .Include(i => i.Payments)
            .Where(i => i.RepairOrder.CustomerId == customer.Id)
            .OrderByDescending(i => i.IssuedAt)
            .Select(i => new
            {
                i.Id,
                i.InvoiceNumber,
                i.Status,
                i.TotalAmount,
                IssuedAt = i.IssuedAt ?? i.CreatedAt,
                PaidAmount = i.Payments.Sum(p => p.Amount),
                Vehicle = new { i.RepairOrder.Vehicle.PlateNumber }
            })
            .ToListAsync();

        return Ok(invoices);
    }

    [HttpGet("invoices/{id}/download")]
    public async Task<IActionResult> DownloadInvoice(Guid id)
    {
        var userId = _tenantContext.UserId;
        var user = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == user.Phone);
        if (customer == null) return NotFound();

        var invoice = await _db.Invoices
            .Include(i => i.RepairOrder)
                .ThenInclude(r => r.Vehicle)
            .Include(i => i.RepairOrder.Customer)
            .Include(i => i.RepairOrder.Tenant)
            .Include(i => i.RepairOrder.Items)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id && i.RepairOrder.CustomerId == customer.Id);

        if (invoice == null) return NotFound();

        var pdfData = new InvoicePdfData(
            invoice.InvoiceNumber,
            invoice.IssuedAt ?? invoice.CreatedAt,
            invoice.RepairOrder.Tenant.Name,
            invoice.RepairOrder.Customer.FullName,
            invoice.RepairOrder.Customer.Phone,
            invoice.RepairOrder.Vehicle.PlateNumber,
            $"{invoice.RepairOrder.Vehicle.Make} {invoice.RepairOrder.Vehicle.Model}",
            invoice.RepairOrder.Items.Select(i => new InvoiceLineItem(i.Description, i.Type.ToString(), i.Quantity, i.UnitPrice, i.TotalPrice)).ToList(),
            invoice.TotalAmount,
            invoice.Payments.Sum(p => p.Amount),
            invoice.TotalAmount - invoice.Payments.Sum(p => p.Amount)
        );

        var pdf = _pdfService.GenerateInvoicePdf(pdfData);
        return File(pdf, "application/pdf", $"invoice-{invoice.InvoiceNumber}.pdf");
    }
}
