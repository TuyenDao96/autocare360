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
[Route("api/v1/parts")]
[Authorize]
public class PartsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public PartsController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] string? cursor, [FromQuery] int limit = 20)
    {
        var query = _db.Parts.Where(p => p.TenantId == _tenantContext.TenantId);

        if (!string.IsNullOrEmpty(search))
            query = query.Where(p => p.Name.Contains(search) || p.Code.Contains(search));

        if (!string.IsNullOrEmpty(cursor) && Guid.TryParse(cursor, out var cursorId))
            query = query.Where(p => p.Id.CompareTo(cursorId) > 0);

        var parts = await query.OrderBy(p => p.Code).Take(limit + 1).ToListAsync();
        var hasMore = parts.Count > limit;
        if (hasMore) parts = parts.Take(limit).ToList();

        return Ok(new { data = parts.Select(MapToDto), nextCursor = hasMore ? parts.Last().Id.ToString() : null });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var part = await _db.Parts.FirstOrDefaultAsync(p => p.Id == id && p.TenantId == _tenantContext.TenantId);
        if (part == null) throw new NotFoundException("Part not found.");
        return Ok(MapToDto(part));
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BranchManager")]
    public async Task<IActionResult> Create([FromBody] CreatePartRequest request)
    {
        if (await _db.Parts.AnyAsync(p => p.Code == request.Code && p.TenantId == _tenantContext.TenantId))
            throw new ConflictException($"Part code '{request.Code}' already exists.");

        var part = new Part
        {
            TenantId = _tenantContext.TenantId,
            Code = request.Code,
            Name = request.Name,
            Unit = request.Unit,
            DefaultPrice = request.DefaultPrice,
            LowStockThreshold = request.LowStockThreshold
        };

        _db.Parts.Add(part);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = part.Id }, MapToDto(part));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BranchManager")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePartRequest request)
    {
        var part = await _db.Parts.FirstOrDefaultAsync(p => p.Id == id && p.TenantId == _tenantContext.TenantId);
        if (part == null) throw new NotFoundException("Part not found.");

        part.Name = request.Name ?? part.Name;
        part.Unit = request.Unit ?? part.Unit;
        if (request.DefaultPrice.HasValue) part.DefaultPrice = request.DefaultPrice.Value;
        if (request.LowStockThreshold.HasValue) part.LowStockThreshold = request.LowStockThreshold.Value;

        await _db.SaveChangesAsync();
        return Ok(MapToDto(part));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var part = await _db.Parts.FirstOrDefaultAsync(p => p.Id == id && p.TenantId == _tenantContext.TenantId);
        if (part == null) throw new NotFoundException("Part not found.");

        _db.Parts.Remove(part);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static object MapToDto(Part p) => new
    {
        p.Id,
        p.TenantId,
        p.Code,
        p.Name,
        p.Unit,
        p.DefaultPrice,
        p.LowStockThreshold,
        p.CreatedAt
    };
}

[ApiController]
[Route("api/v1/stock-transactions")]
[Authorize]
public class StockTransactionsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public StockTransactionsController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BranchManager")]
    public async Task<IActionResult> Create([FromBody] CreateStockTransactionRequest request)
    {
        var part = await _db.Parts.FirstOrDefaultAsync(p => p.Id == request.PartId && p.TenantId == _tenantContext.TenantId);
        if (part == null) throw new NotFoundException("Part not found.");

        var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == request.BranchId && b.TenantId == _tenantContext.TenantId);
        if (branch == null) throw new NotFoundException("Branch not found.");

        var stock = await _db.BranchStocks.FirstOrDefaultAsync(s => s.PartId == request.PartId && s.BranchId == request.BranchId);

        if (request.Type == StockTransactionType.Out)
        {
            if (stock == null || stock.Quantity < request.Quantity)
                throw new Domain.Exceptions.ValidationException("Insufficient stock.");
            stock.Quantity -= request.Quantity;
        }
        else
        {
            if (stock == null)
            {
                stock = new BranchStock
                {
                    PartId = request.PartId,
                    BranchId = request.BranchId,
                    TenantId = _tenantContext.TenantId,
                    Quantity = 0
                };
                _db.BranchStocks.Add(stock);
            }
            stock.Quantity += request.Quantity;
        }

        var tx = new StockTransaction
        {
            PartId = request.PartId,
            BranchId = request.BranchId,
            TenantId = _tenantContext.TenantId,
            Type = request.Type,
            Quantity = request.Quantity,
            ReferenceType = request.ReferenceType,
            ReferenceId = request.ReferenceId,
            CreatedBy = _tenantContext.UserId
        };

        _db.StockTransactions.Add(tx);
        await _db.SaveChangesAsync();

        return Ok(new { tx.Id, tx.Type, tx.Quantity, CurrentStock = stock.Quantity });
    }
}

[ApiController]
[Route("api/v1/branches/{branchId:guid}/stock")]
[Authorize]
public class BranchStockController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public BranchStockController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetStock(Guid branchId)
    {
        var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == branchId && b.TenantId == _tenantContext.TenantId);
        if (branch == null) throw new NotFoundException("Branch not found.");

        var stocks = await _db.BranchStocks
            .Include(s => s.Part)
            .Where(s => s.BranchId == branchId && s.TenantId == _tenantContext.TenantId)
            .ToListAsync();

        return Ok(stocks.Select(s => new
        {
            s.PartId,
            PartCode = s.Part.Code,
            PartName = s.Part.Name,
            Unit = s.Part.Unit,
            s.Quantity,
            s.Part.LowStockThreshold,
            IsLowStock = s.Quantity < s.Part.LowStockThreshold
        }));
    }

    [HttpGet("low")]
    public async Task<IActionResult> GetLowStock(Guid branchId)
    {
        var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == branchId && b.TenantId == _tenantContext.TenantId);
        if (branch == null) throw new NotFoundException("Branch not found.");

        var lowStocks = await _db.BranchStocks
            .Include(s => s.Part)
            .Where(s => s.BranchId == branchId && s.TenantId == _tenantContext.TenantId && s.Quantity < s.Part.LowStockThreshold)
            .ToListAsync();

        return Ok(lowStocks.Select(s => new
        {
            s.PartId,
            PartCode = s.Part.Code,
            PartName = s.Part.Name,
            Unit = s.Part.Unit,
            s.Quantity,
            s.Part.LowStockThreshold,
            Deficit = s.Part.LowStockThreshold - s.Quantity
        }));
    }
}

public record CreatePartRequest(string Code, string Name, string Unit, decimal DefaultPrice, decimal LowStockThreshold);
public record UpdatePartRequest(string? Name, string? Unit, decimal? DefaultPrice, decimal? LowStockThreshold);
public record CreateStockTransactionRequest(Guid PartId, Guid BranchId, StockTransactionType Type, decimal Quantity, string? ReferenceType, Guid? ReferenceId);
