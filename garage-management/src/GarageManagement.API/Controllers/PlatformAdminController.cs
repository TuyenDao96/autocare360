using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/platform")]
[Authorize]
public class PlatformAdminController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public PlatformAdminController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    private IActionResult ForbidIfNotPlatformAdmin()
    {
        if (!_tenantContext.IsPlatformAdmin)
            return Forbid();
        return null!;
    }

    // GET /api/v1/platform/tenants
    [HttpGet("tenants")]
    public async Task<IActionResult> GetTenants([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var tenants = await _db.Tenants
            .IgnoreQueryFilters()
            .Include(t => t.Subscription)
                .ThenInclude(s => s!.Plan)
            .Where(t => t.Slug != "platform")
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new
            {
                t.Id,
                t.Name,
                t.Slug,
                t.Status,
                t.ContactEmail,
                t.EmailVerified,
                Plan = t.Subscription != null ? t.Subscription.Plan.Name : "None",
                SubscriptionStatus = t.Subscription != null ? t.Subscription.Status : (SubscriptionStatus?)null,
                t.CreatedAt
            })
            .ToListAsync();

        var total = await _db.Tenants.IgnoreQueryFilters().CountAsync(t => t.Slug != "platform");
        return Ok(new { Items = tenants, Total = total, Page = page, PageSize = pageSize });
    }

    // POST /api/v1/platform/tenants/{id}/suspend
    [HttpPost("tenants/{id}/suspend")]
    public async Task<IActionResult> SuspendTenant(Guid id)
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var tenant = await _db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id);
        if (tenant == null) return NotFound();

        tenant.Status = TenantStatus.Suspended;

        var sub = await _db.TenantSubscriptions.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == id);
        if (sub != null) sub.Status = SubscriptionStatus.Suspended;

        await _db.SaveChangesAsync();
        return Ok(new { tenant.Id, tenant.Status });
    }

    // POST /api/v1/platform/tenants/{id}/reactivate
    [HttpPost("tenants/{id}/reactivate")]
    public async Task<IActionResult> ReactivateTenant(Guid id)
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var tenant = await _db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id);
        if (tenant == null) return NotFound();

        tenant.Status = TenantStatus.Active;

        var sub = await _db.TenantSubscriptions.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == id);
        if (sub != null) sub.Status = SubscriptionStatus.Active;

        await _db.SaveChangesAsync();
        return Ok(new { tenant.Id, tenant.Status });
    }

    // DELETE /api/v1/platform/tenants/{id}
    [HttpDelete("tenants/{id}")]
    public async Task<IActionResult> DeleteTenant(Guid id)
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var tenant = await _db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id);
        if (tenant == null) return NotFound();

        // Soft delete by suspending
        tenant.Status = TenantStatus.Suspended;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // GET /api/v1/platform/plans
    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans()
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var plans = await _db.SubscriptionPlans
            .IgnoreQueryFilters()
            .OrderBy(p => p.PriceMonthly)
            .ToListAsync();
        return Ok(plans);
    }

    // POST /api/v1/platform/plans
    [HttpPost("plans")]
    public async Task<IActionResult> CreatePlan([FromBody] SubscriptionPlanRequest request)
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var plan = new SubscriptionPlan
        {
            Name = request.Name,
            MaxBranches = request.MaxBranches,
            MaxUsers = request.MaxUsers,
            MaxOrdersPerMonth = request.MaxOrdersPerMonth,
            MaxStorageMb = request.MaxStorageMb,
            FeaturesJson = request.FeaturesJson,
            PriceMonthly = request.PriceMonthly,
            IsActive = true
        };
        _db.SubscriptionPlans.Add(plan);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetPlans), new { id = plan.Id }, plan);
    }

    // PUT /api/v1/platform/plans/{id}
    [HttpPut("plans/{id}")]
    public async Task<IActionResult> UpdatePlan(Guid id, [FromBody] SubscriptionPlanRequest request)
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var plan = await _db.SubscriptionPlans.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Id == id);
        if (plan == null) return NotFound();

        plan.Name = request.Name;
        plan.MaxBranches = request.MaxBranches;
        plan.MaxUsers = request.MaxUsers;
        plan.MaxOrdersPerMonth = request.MaxOrdersPerMonth;
        plan.MaxStorageMb = request.MaxStorageMb;
        plan.FeaturesJson = request.FeaturesJson;
        plan.PriceMonthly = request.PriceMonthly;
        await _db.SaveChangesAsync();
        return Ok(plan);
    }

    // POST /api/v1/platform/tenants/{id}/subscription
    [HttpPost("tenants/{id}/subscription")]
    public async Task<IActionResult> AssignSubscription(Guid id, [FromBody] AssignSubscriptionRequest request)
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var plan = await _db.SubscriptionPlans.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Id == request.PlanId);
        if (plan == null) return NotFound(new { error = "Plan not found." });

        var sub = await _db.TenantSubscriptions.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == id);
        var now = DateTime.UtcNow;

        if (sub == null)
        {
            sub = new TenantSubscription
            {
                TenantId = id,
                PlanId = request.PlanId,
                Status = SubscriptionStatus.Active,
                CurrentPeriodStart = now,
                CurrentPeriodEnd = now.AddMonths(1)
            };
            _db.TenantSubscriptions.Add(sub);
        }
        else
        {
            sub.PlanId = request.PlanId;
            sub.Status = SubscriptionStatus.Active;
        }

        await _db.SaveChangesAsync();
        return Ok(new { sub.Id, sub.Status, PlanName = plan.Name });
    }

    // GET /api/v1/platform/dashboard
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetPlatformDashboard()
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var totalTenants = await _db.Tenants.IgnoreQueryFilters().CountAsync(t => t.Slug != "platform");
        var activeTenants = await _db.Tenants.IgnoreQueryFilters().CountAsync(t => t.Status == TenantStatus.Active && t.Slug != "platform");
        var suspendedTenants = await _db.Tenants.IgnoreQueryFilters().CountAsync(t => t.Status == TenantStatus.Suspended);
        var pendingTenants = await _db.Tenants.IgnoreQueryFilters().CountAsync(t => t.Status == TenantStatus.Pending);

        var mrr = await _db.TenantSubscriptions.IgnoreQueryFilters()
            .Include(ts => ts.Plan)
            .Where(ts => ts.Status == SubscriptionStatus.Active)
            .SumAsync(ts => ts.Plan.PriceMonthly);

        var unpaidInvoices = await _db.PlatformInvoices.IgnoreQueryFilters()
            .CountAsync(i => i.Status == PlatformInvoiceStatus.Sent);

        return Ok(new
        {
            TotalTenants = totalTenants,
            ActiveTenants = activeTenants,
            SuspendedTenants = suspendedTenants,
            PendingTenants = pendingTenants,
            MonthlyRecurringRevenue = mrr,
            UnpaidInvoices = unpaidInvoices
        });
    }

    // GET /api/v1/platform/invoices
    [HttpGet("invoices")]
    public async Task<IActionResult> GetPlatformInvoices([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var invoices = await _db.PlatformInvoices
            .IgnoreQueryFilters()
            .Include(i => i.Tenant)
            .OrderByDescending(i => i.IssuedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(i => new
            {
                i.Id,
                i.Amount,
                i.Status,
                i.IssuedAt,
                i.PaidAt,
                i.PeriodStart,
                i.PeriodEnd,
                TenantName = i.Tenant.Name
            })
            .ToListAsync();

        return Ok(invoices);
    }

    // POST /api/v1/platform/invoices/{id}/mark-paid
    [HttpPost("invoices/{id}/mark-paid")]
    public async Task<IActionResult> MarkInvoicePaid(Guid id)
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var invoice = await _db.PlatformInvoices.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.Id == id);
        if (invoice == null) return NotFound();

        invoice.Status = PlatformInvoiceStatus.Paid;
        invoice.PaidAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { invoice.Id, invoice.Status });
    }

    // GET /api/v1/platform/usage
    [HttpGet("usage")]
    public async Task<IActionResult> GetPlatformUsage()
    {
        if (ForbidIfNotPlatformAdmin() is { } forbid) return forbid;

        var latestMetrics = await _db.UsageMetrics
            .IgnoreQueryFilters()
            .Include(m => m.Tenant)
            .Where(m => m.RecordedAt >= DateTime.UtcNow.AddHours(-2))
            .GroupBy(m => new { m.TenantId, m.Tenant.Name, m.MetricType })
            .Select(g => new
            {
                TenantId = g.Key.TenantId,
                TenantName = g.Key.Name,
                MetricType = g.Key.MetricType,
                Value = g.Max(m => m.Value)
            })
            .ToListAsync();

        return Ok(latestMetrics);
    }
}

public record SubscriptionPlanRequest(string Name, int MaxBranches, int MaxUsers, int MaxOrdersPerMonth, int MaxStorageMb, string? FeaturesJson, decimal PriceMonthly);
public record AssignSubscriptionRequest(Guid PlanId);
