using GarageManagement.Domain.Enums;

namespace GarageManagement.Domain.Entities;

public class Invoice : TenantEntity
{
    public Guid RepairOrderId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public DateTime? IssuedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public RepairOrder RepairOrder { get; set; } = null!;
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public decimal PaidAmount => Payments.Sum(p => p.Amount);
    public decimal RemainingBalance => TotalAmount - PaidAmount;
}
