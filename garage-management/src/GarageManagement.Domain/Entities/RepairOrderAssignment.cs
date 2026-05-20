namespace GarageManagement.Domain.Entities;

public class RepairOrderAssignment : BaseEntity
{
    public Guid RepairOrderId { get; set; }
    public Guid TechnicianId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public RepairOrder RepairOrder { get; set; } = null!;
    public User Technician { get; set; } = null!;
}
