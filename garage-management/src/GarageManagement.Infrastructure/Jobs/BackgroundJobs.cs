using GarageManagement.Infrastructure.Persistence;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GarageManagement.Infrastructure.Jobs;

public class UsageMetricsJob
{
    private readonly AppDbContext _db;
    private readonly ILogger<UsageMetricsJob> _logger;

    public UsageMetricsJob(AppDbContext db, ILogger<UsageMetricsJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [Queue("usage")]
    public async Task ExecuteAsync()
    {
        _logger.LogInformation("Collecting usage metrics at {Time}", DateTime.UtcNow);

        var tenants = await _db.Tenants.IgnoreQueryFilters().ToListAsync();
        var now = DateTime.UtcNow;

        foreach (var tenant in tenants)
        {
            var userCount = await _db.Users.IgnoreQueryFilters()
                .CountAsync(u => u.TenantId == tenant.Id);

            var branchCount = await _db.Branches.IgnoreQueryFilters()
                .CountAsync(b => b.TenantId == tenant.Id);

            var ordersThisMonth = await _db.RepairOrders.IgnoreQueryFilters()
                .CountAsync(r => r.TenantId == tenant.Id && r.ReceivedAt >= now.AddMonths(-1));

            _db.UsageMetrics.AddRange(
                new Domain.Entities.UsageMetric { TenantId = tenant.Id, MetricType = "users", Value = userCount, RecordedAt = now },
                new Domain.Entities.UsageMetric { TenantId = tenant.Id, MetricType = "branches", Value = branchCount, RecordedAt = now },
                new Domain.Entities.UsageMetric { TenantId = tenant.Id, MetricType = "orders_monthly", Value = ordersThisMonth, RecordedAt = now }
            );
        }

        await _db.SaveChangesAsync();
    }
}

public class MaterializedViewRefreshJob
{
    private readonly AppDbContext _db;
    private readonly ILogger<MaterializedViewRefreshJob> _logger;

    public MaterializedViewRefreshJob(AppDbContext db, ILogger<MaterializedViewRefreshJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [Queue("default")]
    public async Task ExecuteAsync()
    {
        _logger.LogInformation("Refreshing materialized views at {Time}", DateTime.UtcNow);
        try
        {
            await _db.Database.ExecuteSqlRawAsync("REFRESH MATERIALIZED VIEW CONCURRENTLY mv_revenue_daily");
            await _db.Database.ExecuteSqlRawAsync("REFRESH MATERIALIZED VIEW CONCURRENTLY mv_technician_kpi");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh materialized views");
        }
    }
}

public class TrialExpirationJob
{
    private readonly AppDbContext _db;
    private readonly ILogger<TrialExpirationJob> _logger;

    public TrialExpirationJob(AppDbContext db, ILogger<TrialExpirationJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [Queue("default")]
    public async Task ExecuteAsync()
    {
        var expiredTrials = await _db.TenantSubscriptions
            .IgnoreQueryFilters()
            .Where(ts => ts.Status == Domain.Enums.SubscriptionStatus.Trial
                && ts.TrialEndsAt.HasValue
                && ts.TrialEndsAt.Value < DateTime.UtcNow)
            .ToListAsync();

        foreach (var sub in expiredTrials)
        {
            sub.Status = Domain.Enums.SubscriptionStatus.Suspended;
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("Expired {Count} trials", expiredTrials.Count);
    }
}

public class MonthlyBillingJob
{
    private readonly AppDbContext _db;
    private readonly ILogger<MonthlyBillingJob> _logger;

    public MonthlyBillingJob(AppDbContext db, ILogger<MonthlyBillingJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [Queue("default")]
    public async Task ExecuteAsync()
    {
        var now = DateTime.UtcNow;
        var periodStart = new DateTime(now.Year, now.Month, 1).AddMonths(-1);
        var periodEnd = new DateTime(now.Year, now.Month, 1).AddDays(-1);

        var activeSubscriptions = await _db.TenantSubscriptions
            .IgnoreQueryFilters()
            .Include(ts => ts.Plan)
            .Where(ts => ts.Status == Domain.Enums.SubscriptionStatus.Active)
            .ToListAsync();

        foreach (var sub in activeSubscriptions)
        {
            if (sub.Plan.PriceMonthly <= 0) continue;

            // Check if invoice already exists for this period
            var exists = await _db.PlatformInvoices
                .IgnoreQueryFilters()
                .AnyAsync(i => i.TenantId == sub.TenantId
                    && i.PeriodStart == periodStart
                    && i.PeriodEnd == periodEnd);

            if (!exists)
            {
                _db.PlatformInvoices.Add(new Domain.Entities.PlatformInvoice
                {
                    TenantId = sub.TenantId,
                    Amount = sub.Plan.PriceMonthly,
                    PeriodStart = periodStart,
                    PeriodEnd = periodEnd,
                    Status = Domain.Enums.PlatformInvoiceStatus.Sent,
                    IssuedAt = now
                });
            }
        }

        await _db.SaveChangesAsync();
    }
}

public class NonPaymentSuspensionJob
{
    private readonly AppDbContext _db;
    private readonly ILogger<NonPaymentSuspensionJob> _logger;

    public NonPaymentSuspensionJob(AppDbContext db, ILogger<NonPaymentSuspensionJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [Queue("default")]
    public async Task ExecuteAsync()
    {
        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);

        // Find tenants with unpaid invoices older than 30 days
        var overdueInvoices = await _db.PlatformInvoices
            .IgnoreQueryFilters()
            .Where(i => i.Status == Domain.Enums.PlatformInvoiceStatus.Sent && i.IssuedAt < thirtyDaysAgo)
            .Select(i => i.TenantId)
            .Distinct()
            .ToListAsync();

        foreach (var tenantId in overdueInvoices)
        {
            var sub = await _db.TenantSubscriptions
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(ts => ts.TenantId == tenantId);

            if (sub != null && sub.Status == Domain.Enums.SubscriptionStatus.Active)
            {
                sub.Status = Domain.Enums.SubscriptionStatus.Suspended;

                var tenant = await _db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tenantId);
                if (tenant != null)
                    tenant.Status = Domain.Enums.TenantStatus.Suspended;
            }
        }

        await _db.SaveChangesAsync();
    }
}
