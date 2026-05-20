using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Exceptions;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/customers")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public CustomersController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? phone, [FromQuery] string? cursor, [FromQuery] int limit = 20)
    {
        var query = _db.Customers.Where(c => c.TenantId == _tenantContext.TenantId);

        if (!string.IsNullOrEmpty(phone))
            query = query.Where(c => c.Phone.Contains(phone));

        if (!string.IsNullOrEmpty(cursor) && Guid.TryParse(cursor, out var cursorId))
            query = query.Where(c => c.Id.CompareTo(cursorId) > 0);

        var customers = await query.OrderBy(c => c.Id).Take(limit + 1).ToListAsync();
        var hasMore = customers.Count > limit;
        if (hasMore) customers = customers.Take(limit).ToList();

        return Ok(new
        {
            data = customers.Select(MapToDto),
            nextCursor = hasMore ? customers.Last().Id.ToString() : null
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var customer = await _db.Customers
            .Include(c => c.Vehicles)
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == _tenantContext.TenantId);
        if (customer == null) throw new NotFoundException("Customer not found.");
        return Ok(MapToDetailDto(customer));
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BranchManager,Receptionist")]
    public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request)
    {
        var customer = new Customer
        {
            TenantId = _tenantContext.TenantId,
            FullName = request.FullName,
            Phone = request.Phone,
            Email = request.Email,
            Address = request.Address,
            Notes = request.Notes
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = customer.Id }, MapToDto(customer));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BranchManager,Receptionist")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerRequest request)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == _tenantContext.TenantId);
        if (customer == null) throw new NotFoundException("Customer not found.");

        customer.FullName = request.FullName ?? customer.FullName;
        customer.Phone = request.Phone ?? customer.Phone;
        customer.Email = request.Email ?? customer.Email;
        customer.Address = request.Address ?? customer.Address;
        customer.Notes = request.Notes ?? customer.Notes;

        await _db.SaveChangesAsync();
        return Ok(MapToDto(customer));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == _tenantContext.TenantId);
        if (customer == null) throw new NotFoundException("Customer not found.");

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:guid}/balance")]
    public async Task<IActionResult> GetBalance(Guid id)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == _tenantContext.TenantId);
        if (customer == null) throw new NotFoundException("Customer not found.");

        var balance = await _db.Invoices
            .Where(i => i.TenantId == _tenantContext.TenantId
                && i.RepairOrder.CustomerId == id
                && (i.Status == Domain.Enums.InvoiceStatus.Issued || i.Status == Domain.Enums.InvoiceStatus.Partial))
            .SumAsync(i => i.TotalAmount - i.Payments.Sum(p => p.Amount));

        return Ok(new { customerId = id, outstandingBalance = balance });
    }

    private static object MapToDto(Customer c) => new
    {
        c.Id,
        c.TenantId,
        c.FullName,
        c.Phone,
        c.Email,
        c.Address,
        c.Notes,
        c.CreatedAt
    };

    private static object MapToDetailDto(Customer c) => new
    {
        c.Id,
        c.TenantId,
        c.FullName,
        c.Phone,
        c.Email,
        c.Address,
        c.Notes,
        c.CreatedAt,
        Vehicles = c.Vehicles.Select(v => new { v.Id, v.PlateNumber, v.Make, v.Model, v.Year })
    };
}

public record CreateCustomerRequest(string FullName, string Phone, string? Email, string? Address, string? Notes);
public record UpdateCustomerRequest(string? FullName, string? Phone, string? Email, string? Address, string? Notes);
