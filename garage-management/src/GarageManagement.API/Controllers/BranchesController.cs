using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Exceptions;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/branches")]
[Authorize]
public class BranchesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public BranchesController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var branches = await _db.Branches
            .Where(b => b.TenantId == _tenantContext.TenantId)
            .OrderBy(b => b.Name)
            .Select(b => MapToDto(b))
            .ToListAsync();
        return Ok(branches);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == id && b.TenantId == _tenantContext.TenantId);
        if (branch == null) throw new NotFoundException("Branch not found.");
        return Ok(MapToDto(branch));
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Create([FromBody] CreateBranchRequest request)
    {
        var branch = new Branch
        {
            TenantId = _tenantContext.TenantId,
            Name = request.Name,
            Address = request.Address,
            Phone = request.Phone,
            IsActive = true
        };

        _db.Branches.Add(branch);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = branch.Id }, MapToDto(branch));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBranchRequest request)
    {
        var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == id && b.TenantId == _tenantContext.TenantId);
        if (branch == null) throw new NotFoundException("Branch not found.");

        branch.Name = request.Name ?? branch.Name;
        branch.Address = request.Address ?? branch.Address;
        branch.Phone = request.Phone ?? branch.Phone;
        if (request.IsActive.HasValue) branch.IsActive = request.IsActive.Value;

        await _db.SaveChangesAsync();
        return Ok(MapToDto(branch));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == id && b.TenantId == _tenantContext.TenantId);
        if (branch == null) throw new NotFoundException("Branch not found.");

        branch.IsActive = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static object MapToDto(Branch b) => new
    {
        b.Id,
        b.TenantId,
        b.Name,
        b.Address,
        b.Phone,
        b.IsActive,
        b.CreatedAt
    };
}

public record CreateBranchRequest(string Name, string? Address, string? Phone);
public record UpdateBranchRequest(string? Name, string? Address, string? Phone, bool? IsActive);
