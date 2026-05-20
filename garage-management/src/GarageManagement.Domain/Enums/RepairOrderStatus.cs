namespace GarageManagement.Domain.Enums;

public enum RepairOrderStatus
{
    Received = 0,
    Inspecting = 1,
    Quoted = 2,
    CustomerApproved = 3,
    Assigned = 4,
    Repairing = 5,
    QC = 6,
    Completed = 7,
    Cancelled = 8
}
