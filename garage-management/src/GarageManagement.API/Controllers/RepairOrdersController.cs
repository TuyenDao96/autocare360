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
[Route("api/v1/repair-orders")]
[Authorize]
public class RepairOrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public RepairOrdersController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] RepairOrderStatus? status,
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        [FromQuery] Guid? customerId,
        [FromQuery] string? cursor,
        [FromQuery] int limit = 20)
    {
        var query = _db.RepairOrders
            .Include(r => r.Customer)
            .Include(r => r.Vehicle)
            .Include(r => r.Branch)
            .Where(r => r.TenantId == _tenantContext.TenantId);

        if (status.HasValue) query = query.Where(r => r.Status == status.Value);
        if (branchId.HasValue) query = query.Where(r => r.BranchId == branchId.Value);
        if (dateFrom.HasValue) query = query.Where(r => r.ReceivedAt >= dateFrom.Value);
        if (dateTo.HasValue) query = query.Where(r => r.ReceivedAt <= dateTo.Value);
        if (customerId.HasValue) query = query.Where(r => r.CustomerId == customerId.Value);

        // Technician sees only assigned orders
        if (_tenantContext.Role == "Technician")
        {
            var techId = _tenantContext.UserId;
            query = query.Where(r => r.Assignments.Any(a => a.TechnicianId == techId));
        }

        if (!string.IsNullOrEmpty(cursor) && Guid.TryParse(cursor, out var cursorId))
            query = query.Where(r => r.Id.CompareTo(cursorId) > 0);

        var orders = await query.OrderByDescending(r => r.ReceivedAt).Take(limit + 1).ToListAsync();
        var hasMore = orders.Count > limit;
        if (hasMore) orders = orders.Take(limit).ToList();

        return Ok(new
        {
            data = orders.Select(MapToListDto),
            nextCursor = hasMore ? orders.Last().Id.ToString() : null
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var order = await _db.RepairOrders
            .Include(r => r.Customer)
            .Include(r => r.Vehicle)
            .Include(r => r.Branch)
            .Include(r => r.Items).ThenInclude(i => i.Part)
            .Include(r => r.StatusHistory)
            .Include(r => r.Assignments).ThenInclude(a => a.Technician)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == _tenantContext.TenantId);

        if (order == null) throw new NotFoundException("Repair order not found.");
        return Ok(MapToDetailDto(order));
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BranchManager,Receptionist")]
    public async Task<IActionResult> Create([FromBody] CreateRepairOrderRequest request)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.TenantId == _tenantContext.TenantId);
        if (customer == null) throw new NotFoundException("Customer not found.");

        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == request.VehicleId && v.TenantId == _tenantContext.TenantId);
        if (vehicle == null) throw new NotFoundException("Vehicle not found.");

        var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == request.BranchId && b.TenantId == _tenantContext.TenantId);
        if (branch == null) throw new NotFoundException("Branch not found.");

        var order = new RepairOrder
        {
            TenantId = _tenantContext.TenantId,
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            VehicleId = request.VehicleId,
            Notes = request.Notes,
            Status = RepairOrderStatus.Received,
            ReceivedAt = DateTime.UtcNow
        };

        order.StatusHistory.Add(new RepairOrderStatusHistory
        {
            FromStatus = RepairOrderStatus.Received,
            ToStatus = RepairOrderStatus.Received,
            ChangedBy = _tenantContext.UserId,
            ChangedAt = DateTime.UtcNow,
            Notes = "Order created"
        });

        _db.RepairOrders.Add(order);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = order.Id }, MapToListDto(order));
    }

    [HttpPost("{id:guid}/transition")]
    public async Task<IActionResult> Transition(Guid id, [FromBody] TransitionRequest request)
    {
        var order = await _db.RepairOrders
            .Include(r => r.StatusHistory)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == _tenantContext.TenantId);

        if (order == null) throw new NotFoundException("Repair order not found.");

        // Role-based transition rules
        ValidateTransitionPermission(order.Status, request.TargetStatus, _tenantContext.Role);

        order.Transition(request.TargetStatus, _tenantContext.UserId, request.Notes);
        await _db.SaveChangesAsync();

        return Ok(new { order.Id, order.Status, order.UpdatedAt });
    }

    [HttpPost("{id:guid}/assignments")]
    [Authorize(Roles = "SuperAdmin,BranchManager,Receptionist")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignRequest request)
    {
        var order = await _db.RepairOrders
            .Include(r => r.Assignments)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == _tenantContext.TenantId);

        if (order == null) throw new NotFoundException("Repair order not found.");

        var technician = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.TechnicianId && u.TenantId == _tenantContext.TenantId && u.Role == UserRole.Technician);
        if (technician == null) throw new NotFoundException("Technician not found.");

        var assignment = new RepairOrderAssignment
        {
            RepairOrderId = id,
            TechnicianId = request.TechnicianId,
            AssignedAt = DateTime.UtcNow
        };

        _db.RepairOrderAssignments.Add(assignment);
        await _db.SaveChangesAsync();

        return Ok(new { assignment.Id, assignment.TechnicianId, assignment.AssignedAt });
    }

    [HttpGet("{id:guid}/items")]
    public async Task<IActionResult> GetItems(Guid id)
    {
        var order = await _db.RepairOrders.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == _tenantContext.TenantId);
        if (order == null) throw new NotFoundException("Repair order not found.");

        var items = await _db.RepairOrderItems
            .Include(i => i.Part)
            .Where(i => i.RepairOrderId == id)
            .ToListAsync();

        return Ok(items.Select(i => new
        {
            i.Id,
            i.Type,
            i.PartId,
            PartCode = i.Part?.Code,
            PartName = i.Part?.Name,
            i.Description,
            i.Quantity,
            i.UnitPrice,
            i.TotalPrice
        }));
    }

    [HttpPost("{id:guid}/items")]
    [Authorize(Roles = "SuperAdmin,BranchManager,Receptionist")]
    public async Task<IActionResult> AddItem(Guid id, [FromBody] AddItemRequest request)
    {
        var order = await _db.RepairOrders
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == _tenantContext.TenantId);

        if (order == null) throw new NotFoundException("Repair order not found.");

        decimal unitPrice = request.UnitPrice;

        if (request.Type == RepairOrderItemType.Part && request.PartId.HasValue)
        {
            var part = await _db.Parts.FirstOrDefaultAsync(p => p.Id == request.PartId && p.TenantId == _tenantContext.TenantId);
            if (part == null) throw new NotFoundException("Part not found.");

            // Check and deduct stock
            var stock = await _db.BranchStocks.FirstOrDefaultAsync(s => s.PartId == request.PartId && s.BranchId == order.BranchId);
            if (stock == null || stock.Quantity < request.Quantity)
                throw new Domain.Exceptions.ValidationException("Insufficient stock.");

            stock.Quantity -= request.Quantity;

            var stockTx = new StockTransaction
            {
                PartId = request.PartId.Value,
                BranchId = order.BranchId,
                TenantId = _tenantContext.TenantId,
                Type = StockTransactionType.Out,
                Quantity = request.Quantity,
                ReferenceType = "RepairOrder",
                ReferenceId = id,
                CreatedBy = _tenantContext.UserId
            };
            _db.StockTransactions.Add(stockTx);

            if (unitPrice == 0) unitPrice = part.DefaultPrice;
        }

        var item = new RepairOrderItem
        {
            RepairOrderId = id,
            Type = request.Type,
            PartId = request.PartId,
            Description = request.Description,
            Quantity = request.Quantity,
            UnitPrice = unitPrice,
            TotalPrice = request.Quantity * unitPrice
        };

        order.Items.Add(item);
        order.RecalculateTotal();
        await _db.SaveChangesAsync();

        return Ok(new { item.Id, item.Type, item.Description, item.Quantity, item.UnitPrice, item.TotalPrice });
    }

    [HttpDelete("{id:guid}/items/{itemId:guid}")]
    [Authorize(Roles = "SuperAdmin,BranchManager,Receptionist")]
    public async Task<IActionResult> RemoveItem(Guid id, Guid itemId)
    {
        var order = await _db.RepairOrders
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == _tenantContext.TenantId);

        if (order == null) throw new NotFoundException("Repair order not found.");

        var item = order.Items.FirstOrDefault(i => i.Id == itemId);
        if (item == null) throw new NotFoundException("Item not found.");

        // Restore stock if it was a part
        if (item.Type == RepairOrderItemType.Part && item.PartId.HasValue)
        {
            var stock = await _db.BranchStocks.FirstOrDefaultAsync(s => s.PartId == item.PartId && s.BranchId == order.BranchId);
            if (stock != null)
                stock.Quantity += item.Quantity;

            var stockTx = new StockTransaction
            {
                PartId = item.PartId.Value,
                BranchId = order.BranchId,
                TenantId = _tenantContext.TenantId,
                Type = StockTransactionType.In,
                Quantity = item.Quantity,
                ReferenceType = "RepairOrderRemoval",
                ReferenceId = id,
                CreatedBy = _tenantContext.UserId
            };
            _db.StockTransactions.Add(stockTx);
        }

        order.Items.Remove(item);
        order.RecalculateTotal();
        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id:guid}/photos")]
    public async Task<IActionResult> GetPhotos(Guid id, [FromServices] IMinioService minioService)
    {
        var order = await _db.RepairOrders.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == _tenantContext.TenantId);
        if (order == null) throw new NotFoundException("Repair order not found.");

        var photos = await _db.Photos.Where(p => p.RepairOrderId == id).ToListAsync();

        var result = new List<object>();
        foreach (var photo in photos)
        {
            var url = await minioService.GeneratePresignedGetUrlAsync(photo.Bucket, photo.ObjectKey);
            result.Add(new
            {
                photo.Id,
                photo.OriginalFilename,
                photo.Type,
                photo.UploadedAt,
                ViewUrl = url
            });
        }

        return Ok(result);
    }

    private static void ValidateTransitionPermission(RepairOrderStatus from, RepairOrderStatus to, string role)
    {
        // Role-based transition rules
        var allowedByRole = new Dictionary<string, HashSet<(RepairOrderStatus, RepairOrderStatus)>>
        {
            ["Receptionist"] = new()
            {
                (RepairOrderStatus.Received, RepairOrderStatus.Inspecting),
                (RepairOrderStatus.Received, RepairOrderStatus.Cancelled),
                (RepairOrderStatus.Inspecting, RepairOrderStatus.Quoted),
                (RepairOrderStatus.Inspecting, RepairOrderStatus.Cancelled),
                (RepairOrderStatus.Quoted, RepairOrderStatus.CustomerApproved),
                (RepairOrderStatus.Quoted, RepairOrderStatus.Cancelled)
            },
            ["Technician"] = new()
            {
                (RepairOrderStatus.Assigned, RepairOrderStatus.Repairing),
                (RepairOrderStatus.Repairing, RepairOrderStatus.QC),
                (RepairOrderStatus.QC, RepairOrderStatus.Repairing)
            },
            ["BranchManager"] = new()
            {
                (RepairOrderStatus.QC, RepairOrderStatus.Completed),
                (RepairOrderStatus.CustomerApproved, RepairOrderStatus.Assigned)
            }
        };

        if (role == "SuperAdmin") return; // SuperAdmin can do any valid transition

        if (allowedByRole.TryGetValue(role, out var allowed) && allowed.Contains((from, to)))
            return;

        // BranchManager can also do Receptionist transitions
        if (role == "BranchManager")
        {
            if (allowedByRole["Receptionist"].Contains((from, to))) return;
        }

        throw new ForbiddenException($"Role '{role}' cannot perform this transition.");
    }

    private static object MapToListDto(RepairOrder r) => new
    {
        r.Id,
        r.TenantId,
        r.BranchId,
        r.CustomerId,
        r.VehicleId,
        Status = r.Status.ToString(),
        r.ReceivedAt,
        r.CompletedAt,
        r.TotalAmount,
        r.Notes
    };

    private static object MapToDetailDto(RepairOrder r) => new
    {
        r.Id,
        r.TenantId,
        r.BranchId,
        r.CustomerId,
        r.VehicleId,
        Status = r.Status.ToString(),
        r.ReceivedAt,
        r.CompletedAt,
        r.TotalAmount,
        r.Notes,
        Customer = r.Customer != null ? new { r.Customer.Id, r.Customer.FullName, r.Customer.Phone } : null,
        Vehicle = r.Vehicle != null ? new { r.Vehicle.Id, r.Vehicle.PlateNumber, r.Vehicle.Make, r.Vehicle.Model } : null,
        Branch = r.Branch != null ? new { r.Branch.Id, r.Branch.Name } : null,
        Items = r.Items.Select(i => new { i.Id, i.Type, i.Description, i.Quantity, i.UnitPrice, i.TotalPrice }),
        StatusHistory = r.StatusHistory.OrderBy(h => h.ChangedAt).Select(h => new { h.FromStatus, h.ToStatus, h.ChangedBy, h.ChangedAt, h.Notes }),
        Assignments = r.Assignments.Select(a => new { a.Id, a.TechnicianId, TechnicianName = a.Technician?.FullName, a.AssignedAt })
    };
}

public record CreateRepairOrderRequest(Guid BranchId, Guid CustomerId, Guid VehicleId, string? Notes);
public record TransitionRequest(RepairOrderStatus TargetStatus, string? Notes);
public record AssignRequest(Guid TechnicianId);
public record AddItemRequest(RepairOrderItemType Type, Guid? PartId, string Description, decimal Quantity, decimal UnitPrice);
