using GarageManagement.Domain.Enums;

namespace GarageManagement.Domain.Entities;

public class RepairOrderItem : BaseEntity
{
    public Guid RepairOrderId { get; set; }
    public RepairOrderItemType Type { get; set; }
    public Guid? PartId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }

    public RepairOrder RepairOrder { get; set; } = null!;
    public Part? Part { get; set; }
}
