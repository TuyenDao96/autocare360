using GarageManagement.Domain.Enums;
using GarageManagement.Domain.Exceptions;

namespace GarageManagement.Domain.Entities;

public class RepairOrder : TenantEntity
{
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid VehicleId { get; set; }
    public RepairOrderStatus Status { get; set; } = RepairOrderStatus.Received;
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    public Guid? AppointmentId { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public Vehicle Vehicle { get; set; } = null!;
    public ICollection<RepairOrderItem> Items { get; set; } = new List<RepairOrderItem>();
    public ICollection<RepairOrderStatusHistory> StatusHistory { get; set; } = new List<RepairOrderStatusHistory>();
    public ICollection<RepairOrderAssignment> Assignments { get; set; } = new List<RepairOrderAssignment>();
    public ICollection<Photo> Photos { get; set; } = new List<Photo>();
    public Invoice? Invoice { get; set; }
    public Appointment? Appointment { get; set; }

    private static readonly Dictionary<RepairOrderStatus, RepairOrderStatus[]> ValidTransitions = new()
    {
        [RepairOrderStatus.Received] = [RepairOrderStatus.Inspecting, RepairOrderStatus.Cancelled],
        [RepairOrderStatus.Inspecting] = [RepairOrderStatus.Quoted, RepairOrderStatus.Cancelled],
        [RepairOrderStatus.Quoted] = [RepairOrderStatus.CustomerApproved, RepairOrderStatus.Cancelled],
        [RepairOrderStatus.CustomerApproved] = [RepairOrderStatus.Assigned],
        [RepairOrderStatus.Assigned] = [RepairOrderStatus.Repairing],
        [RepairOrderStatus.Repairing] = [RepairOrderStatus.QC],
        [RepairOrderStatus.QC] = [RepairOrderStatus.Completed, RepairOrderStatus.Repairing],
        [RepairOrderStatus.Completed] = [],
        [RepairOrderStatus.Cancelled] = []
    };

    public void Transition(RepairOrderStatus targetStatus, Guid changedBy, string? notes = null)
    {
        if (!ValidTransitions.TryGetValue(Status, out var allowed) || !allowed.Contains(targetStatus))
            throw new DomainException($"Invalid transition from {Status} to {targetStatus}");

        var history = new RepairOrderStatusHistory
        {
            RepairOrderId = Id,
            FromStatus = Status,
            ToStatus = targetStatus,
            ChangedBy = changedBy,
            ChangedAt = DateTime.UtcNow,
            Notes = notes
        };

        StatusHistory.Add(history);
        Status = targetStatus;

        if (targetStatus == RepairOrderStatus.Completed)
            CompletedAt = DateTime.UtcNow;
    }

    public bool CanTransitionTo(RepairOrderStatus targetStatus)
    {
        return ValidTransitions.TryGetValue(Status, out var allowed) && allowed.Contains(targetStatus);
    }

    public void RecalculateTotal()
    {
        TotalAmount = Items.Sum(i => i.TotalPrice);
    }
}
