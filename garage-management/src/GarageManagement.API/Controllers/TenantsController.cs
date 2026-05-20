using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Exceptions;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/tenants")]
public class TenantsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public TenantsController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterTenantRequest request)
    {
        if (await _db.Tenants.AnyAsync(t => t.Slug == request.Slug))
            throw new ConflictException($"Slug '{request.Slug}' is already taken.");

        var tenant = new Tenant
        {
            Name = request.Name,
            Slug = request.Slug,
            LogoUrl = request.LogoUrl,
            PrimaryColor = request.PrimaryColor,
            SecondaryColor = request.SecondaryColor
        };

        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCurrent), new { }, MapToDto(tenant));
    }

    [HttpGet("current")]
    [Authorize]
    public async Task<IActionResult> GetCurrent()
    {
        var tenant = await _db.Tenants.FindAsync(_tenantContext.TenantId);
        if (tenant == null) throw new NotFoundException("Tenant not found.");
        return Ok(MapToDto(tenant));
    }

    [HttpPut("current")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> UpdateBranding([FromBody] UpdateBrandingRequest request)
    {
        var tenant = await _db.Tenants.FindAsync(_tenantContext.TenantId);
        if (tenant == null) throw new NotFoundException("Tenant not found.");

        tenant.Name = request.Name ?? tenant.Name;
        tenant.LogoUrl = request.LogoUrl ?? tenant.LogoUrl;
        tenant.PrimaryColor = request.PrimaryColor ?? tenant.PrimaryColor;
        tenant.SecondaryColor = request.SecondaryColor ?? tenant.SecondaryColor;

        await _db.SaveChangesAsync();
        return Ok(MapToDto(tenant));
    }

    private static object MapToDto(Tenant t) => new
    {
        t.Id,
        t.Name,
        t.Slug,
        t.LogoUrl,
        t.PrimaryColor,
        t.SecondaryColor,
        t.CreatedAt
    };
}

public record RegisterTenantRequest(string Name, string Slug, string? LogoUrl, string? PrimaryColor, string? SecondaryColor);
public record UpdateBrandingRequest(string? Name, string? LogoUrl, string? PrimaryColor, string? SecondaryColor);
