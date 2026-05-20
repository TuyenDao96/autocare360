using GarageManagement.Domain.Enums;

namespace GarageManagement.Domain.Entities;

public class RepairOrderStatusHistory : BaseEntity
{
    public Guid RepairOrderId { get; set; }
    public RepairOrderStatus FromStatus { get; set; }
    public RepairOrderStatus ToStatus { get; set; }
    public Guid ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }

    public RepairOrder RepairOrder { get; set; } = null!;
}
