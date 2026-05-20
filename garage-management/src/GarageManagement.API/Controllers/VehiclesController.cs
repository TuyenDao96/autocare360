using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Exceptions;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/vehicles")]
[Authorize]
public class VehiclesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public VehiclesController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? plate, [FromQuery] Guid? customerId, [FromQuery] string? cursor, [FromQuery] int limit = 20)
    {
        var query = _db.Vehicles.Where(v => v.TenantId == _tenantContext.TenantId);

        if (!string.IsNullOrEmpty(plate))
            query = query.Where(v => v.PlateNumber.Contains(plate));

        if (customerId.HasValue)
            query = query.Where(v => v.CustomerId == customerId.Value);

        if (!string.IsNullOrEmpty(cursor) && Guid.TryParse(cursor, out var cursorId))
            query = query.Where(v => v.Id.CompareTo(cursorId) > 0);

        var vehicles = await query.OrderBy(v => v.Id).Take(limit + 1).ToListAsync();
        var hasMore = vehicles.Count > limit;
        if (hasMore) vehicles = vehicles.Take(limit).ToList();

        return Ok(new
        {
            data = vehicles.Select(MapToDto),
            nextCursor = hasMore ? vehicles.Last().Id.ToString() : null
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var vehicle = await _db.Vehicles
            .Include(v => v.Customer)
            .FirstOrDefaultAsync(v => v.Id == id && v.TenantId == _tenantContext.TenantId);
        if (vehicle == null) throw new NotFoundException("Vehicle not found.");
        return Ok(MapToDetailDto(vehicle));
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BranchManager,Receptionist")]
    public async Task<IActionResult> Create([FromBody] CreateVehicleRequest request)
    {
        if (await _db.Vehicles.AnyAsync(v => v.PlateNumber == request.PlateNumber && v.TenantId == _tenantContext.TenantId))
            throw new ConflictException($"Plate number '{request.PlateNumber}' already exists in this tenant.");

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.TenantId == _tenantContext.TenantId);
        if (customer == null) throw new NotFoundException("Customer not found.");

        var vehicle = new Vehicle
        {
            TenantId = _tenantContext.TenantId,
            CustomerId = request.CustomerId,
            PlateNumber = request.PlateNumber,
            Make = request.Make,
            Model = request.Model,
            Year = request.Year,
            Vin = request.Vin,
            Color = request.Color,
            Notes = request.Notes
        };

        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = vehicle.Id }, MapToDto(vehicle));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BranchManager,Receptionist")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateVehicleRequest request)
    {
        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == id && v.TenantId == _tenantContext.TenantId);
        if (vehicle == null) throw new NotFoundException("Vehicle not found.");

        vehicle.Make = request.Make ?? vehicle.Make;
        vehicle.Model = request.Model ?? vehicle.Model;
        if (request.Year.HasValue) vehicle.Year = request.Year.Value;
        vehicle.Vin = request.Vin ?? vehicle.Vin;
        vehicle.Color = request.Color ?? vehicle.Color;
        vehicle.Notes = request.Notes ?? vehicle.Notes;

        await _db.SaveChangesAsync();
        return Ok(MapToDto(vehicle));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == id && v.TenantId == _tenantContext.TenantId);
        if (vehicle == null) throw new NotFoundException("Vehicle not found.");

        _db.Vehicles.Remove(vehicle);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:guid}/repair-history")]
    public async Task<IActionResult> RepairHistory(Guid id)
    {
        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == id && v.TenantId == _tenantContext.TenantId);
        if (vehicle == null) throw new NotFoundException("Vehicle not found.");

        var orders = await _db.RepairOrders
            .Where(r => r.VehicleId == id && r.TenantId == _tenantContext.TenantId)
            .Include(r => r.Branch)
            .Include(r => r.Items)
            .OrderByDescending(r => r.ReceivedAt)
            .ToListAsync();

        return Ok(orders.Select(r => new
        {
            r.Id,
            r.Status,
            r.ReceivedAt,
            r.CompletedAt,
            r.TotalAmount,
            r.Notes,
            Branch = new { r.Branch.Id, r.Branch.Name },
            ItemCount = r.Items.Count
        }));
    }

    private static object MapToDto(Vehicle v) => new
    {
        v.Id,
        v.TenantId,
        v.CustomerId,
        v.PlateNumber,
        v.Make,
        v.Model,
        v.Year,
        v.Vin,
        v.Color,
        v.Notes,
        v.CreatedAt
    };

    private static object MapToDetailDto(Vehicle v) => new
    {
        v.Id,
        v.TenantId,
        v.CustomerId,
        v.PlateNumber,
        v.Make,
        v.Model,
        v.Year,
        v.Vin,
        v.Color,
        v.Notes,
        v.CreatedAt,
        Customer = v.Customer != null ? new { v.Customer.Id, v.Customer.FullName, v.Customer.Phone } : null
    };
}

public record CreateVehicleRequest(Guid CustomerId, string PlateNumber, string Make, string Model, int Year, string? Vin, string? Color, string? Notes);
public record UpdateVehicleRequest(string? Make, string? Model, int? Year, string? Vin, string? Color, string? Notes);
