using GarageManagement.Domain.Enums;

namespace GarageManagement.Domain.Entities;

public class SubscriptionPlan : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public int MaxBranches { get; set; }
    public int MaxUsers { get; set; }
    public int MaxOrdersPerMonth { get; set; }
    public int MaxStorageMb { get; set; }
    public string? FeaturesJson { get; set; }
    public decimal PriceMonthly { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<TenantSubscription> TenantSubscriptions { get; set; } = new List<TenantSubscription>();
}

public class TenantSubscription : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid PlanId { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Trial;
    public DateTime? TrialEndsAt { get; set; }
    public DateTime CurrentPeriodStart { get; set; }
    public DateTime CurrentPeriodEnd { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public SubscriptionPlan Plan { get; set; } = null!;
}

public class UsageMetric : BaseEntity
{
    public Guid TenantId { get; set; }
    public string MetricType { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

    public Tenant Tenant { get; set; } = null!;
}

public class PlatformInvoice : BaseEntity
{
    public Guid TenantId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public PlatformInvoiceStatus Status { get; set; } = PlatformInvoiceStatus.Draft;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
