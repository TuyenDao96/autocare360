using GarageManagement.Application.Interfaces;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace GarageManagement.Infrastructure.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;

    public SubscriptionService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<PlanLimits?> GetTenantLimitsAsync(Guid tenantId)
    {
        var cacheKey = $"plan_limits_{tenantId}";
        if (_cache.TryGetValue(cacheKey, out PlanLimits? cached))
            return cached;

        var subscription = await _db.TenantSubscriptions
            .IgnoreQueryFilters()
            .Include(ts => ts.Plan)
            .FirstOrDefaultAsync(ts => ts.TenantId == tenantId);

        if (subscription?.Plan == null) return null;

        var features = new List<string>();
        if (!string.IsNullOrEmpty(subscription.Plan.FeaturesJson))
        {
            try
            {
                features = JsonSerializer.Deserialize<List<string>>(subscription.Plan.FeaturesJson) ?? new();
            }
            catch { }
        }

        var limits = new PlanLimits(
            subscription.Plan.MaxBranches,
            subscription.Plan.MaxUsers,
            subscription.Plan.MaxOrdersPerMonth,
            subscription.Plan.MaxStorageMb,
            features
        );

        _cache.Set(cacheKey, limits, TimeSpan.FromMinutes(5));
        return limits;
    }

    public async Task<bool> CheckLimitAsync(Guid tenantId, string limitType)
    {
        var limits = await GetTenantLimitsAsync(tenantId);
        if (limits == null) return true; // No plan = no limits (free tier)

        return limitType switch
        {
            "branches" => await _db.Branches.IgnoreQueryFilters().CountAsync(b => b.TenantId == tenantId) < limits.MaxBranches,
            "users" => await _db.Users.IgnoreQueryFilters().CountAsync(u => u.TenantId == tenantId) < limits.MaxUsers,
            "orders_monthly" => await _db.RepairOrders.IgnoreQueryFilters()
                .CountAsync(r => r.TenantId == tenantId && r.ReceivedAt >= DateTime.UtcNow.AddMonths(-1)) < limits.MaxOrdersPerMonth,
            _ => true
        };
    }

    public async Task<bool> HasFeatureAsync(Guid tenantId, string featureName)
    {
        var limits = await GetTenantLimitsAsync(tenantId);
        return limits?.Features.Contains(featureName) ?? false;
    }
}
