namespace GarageManagement.Domain.Entities;

public class MaintenanceRule : TenantEntity
{
    public string ServiceType { get; set; } = string.Empty;
    public int? IntervalMonths { get; set; }
    public int? IntervalKm { get; set; }
    public int ReminderDaysBefore { get; set; } = 7;
    public bool IsActive { get; set; } = true;

    public Tenant Tenant { get; set; } = null!;
}

public class ReminderLog : TenantEntity
{
    public Guid VehicleId { get; set; }
    public Guid RuleId { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public string Channel { get; set; } = "zalo";
    public string Status { get; set; } = "sent";

    public Tenant Tenant { get; set; } = null!;
    public Vehicle Vehicle { get; set; } = null!;
    public MaintenanceRule Rule { get; set; } = null!;
}
