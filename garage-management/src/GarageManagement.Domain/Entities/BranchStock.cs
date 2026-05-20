namespace GarageManagement.Domain.Entities;

public class BranchStock : BaseEntity
{
    public Guid PartId { get; set; }
    public Guid BranchId { get; set; }
    public Guid TenantId { get; set; }
    public decimal Quantity { get; set; }

    public Part Part { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}
