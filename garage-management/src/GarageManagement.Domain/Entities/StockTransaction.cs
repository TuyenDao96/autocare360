using GarageManagement.Domain.Enums;

namespace GarageManagement.Domain.Entities;

public class StockTransaction : BaseEntity
{
    public Guid PartId { get; set; }
    public Guid BranchId { get; set; }
    public Guid TenantId { get; set; }
    public StockTransactionType Type { get; set; }
    public decimal Quantity { get; set; }
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public Guid CreatedBy { get; set; }

    public Part Part { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}
