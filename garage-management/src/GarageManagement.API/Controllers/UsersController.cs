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
[Route("api/v1/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IPasswordHasher _passwordHasher;

    public UsersController(AppDbContext db, ITenantContext tenantContext, IPasswordHasher passwordHasher)
    {
        _db = db;
        _tenantContext = tenantContext;
        _passwordHasher = passwordHasher;
    }

    [HttpGet]
    [Authorize(Roles = "SuperAdmin,BranchManager")]
    public async Task<IActionResult> List()
    {
        var query = _db.Users.Where(u => u.TenantId == _tenantContext.TenantId);

        if (_tenantContext.Role == "BranchManager" && _tenantContext.BranchId.HasValue)
            query = query.Where(u => u.BranchId == _tenantContext.BranchId);

        var users = await query.OrderBy(u => u.FullName).Select(u => MapToDto(u)).ToListAsync();
        return Ok(users);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BranchManager")]
    public async Task<IActionResult> Get(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.TenantId == _tenantContext.TenantId);
        if (user == null) throw new NotFoundException("User not found.");
        return Ok(MapToDto(user));
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,BranchManager")]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        if (request.Email != null && await _db.Users.AnyAsync(u => u.Email == request.Email && u.TenantId == _tenantContext.TenantId))
            throw new ConflictException("Email already exists.");

        var user = new User
        {
            TenantId = _tenantContext.TenantId,
            Email = request.Email,
            Phone = request.Phone,
            FullName = request.FullName,
            Role = request.Role,
            BranchId = request.BranchId,
            PasswordHash = _passwordHasher.Hash(request.Password ?? "Temp@123"),
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = user.Id }, MapToDto(user));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,BranchManager")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.TenantId == _tenantContext.TenantId);
        if (user == null) throw new NotFoundException("User not found.");

        user.FullName = request.FullName ?? user.FullName;
        user.BranchId = request.BranchId ?? user.BranchId;
        if (request.Role.HasValue) user.Role = request.Role.Value;
        if (request.IsActive.HasValue) user.IsActive = request.IsActive.Value;
        if (!string.IsNullOrEmpty(request.Password))
            user.PasswordHash = _passwordHasher.Hash(request.Password);

        await _db.SaveChangesAsync();
        return Ok(MapToDto(user));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.TenantId == _tenantContext.TenantId);
        if (user == null) throw new NotFoundException("User not found.");

        user.IsActive = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static object MapToDto(User u) => new
    {
        u.Id,
        u.TenantId,
        u.Email,
        u.Phone,
        u.FullName,
        Role = u.Role.ToString(),
        u.BranchId,
        u.IsActive,
        u.CreatedAt
    };
}

public record CreateUserRequest(string FullName, string? Email, string? Phone, UserRole Role, Guid? BranchId, string? Password);
public record UpdateUserRequest(string? FullName, UserRole? Role, Guid? BranchId, bool? IsActive, string? Password);
