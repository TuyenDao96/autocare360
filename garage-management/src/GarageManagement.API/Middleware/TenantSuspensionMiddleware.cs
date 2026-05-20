using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Middleware;

/// <summary>
/// Checks if the tenant is suspended and blocks access with 403.
/// </summary>
public class TenantSuspensionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantSuspensionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, AppDbContext db)
    {
        // Skip for unauthenticated requests, platform admin, and non-API routes
        if (!tenantContext.IsAuthenticated || tenantContext.IsPlatformAdmin
            || !context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        // Skip for auth endpoints
        if (context.Request.Path.StartsWithSegments("/api/v1/auth")
            || context.Request.Path.StartsWithSegments("/api/v1/register")
            || context.Request.Path.StartsWithSegments("/api/v1/verify-email"))
        {
            await _next(context);
            return;
        }

        var tenantId = tenantContext.TenantId;
        if (tenantId == Guid.Empty)
        {
            await _next(context);
            return;
        }

        var tenant = await db.Tenants.IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant?.Status == TenantStatus.Suspended)
        {
            context.Response.StatusCode = 403;
            await context.Response.WriteAsJsonAsync(new { error = "Tenant account is suspended. Please contact support." });
            return;
        }

        await _next(context);
    }
}
