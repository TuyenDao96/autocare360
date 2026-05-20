using GarageManagement.Domain.Enums;

namespace GarageManagement.Domain.Entities;

public class Appointment : TenantEntity
{
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid VehicleId { get; set; }
    public string ServiceType { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public TimeSpan ScheduledTime { get; set; }
    public int DurationMinutes { get; set; } = 60;
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public Guid? RepairOrderId { get; set; }
    public string? Notes { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public Vehicle Vehicle { get; set; } = null!;
    public RepairOrder? RepairOrder { get; set; }
}

public class AppointmentSlot : TenantEntity
{
    public Guid BranchId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int MaxConcurrent { get; set; } = 3;

    public Tenant Tenant { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}
