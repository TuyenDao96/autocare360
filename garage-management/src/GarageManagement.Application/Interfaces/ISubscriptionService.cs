namespace GarageManagement.Application.Interfaces;

public interface ISubscriptionService
{
    Task<PlanLimits?> GetTenantLimitsAsync(Guid tenantId);
    Task<bool> CheckLimitAsync(Guid tenantId, string limitType);
    Task<bool> HasFeatureAsync(Guid tenantId, string featureName);
}

public record PlanLimits(
    int MaxBranches,
    int MaxUsers,
    int MaxOrdersPerMonth,
    int MaxStorageMb,
    List<string> Features
);
