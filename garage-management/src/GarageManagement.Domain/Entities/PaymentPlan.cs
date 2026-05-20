using GarageManagement.Domain.Enums;

namespace GarageManagement.Domain.Entities;

public class PaymentPlan : TenantEntity
{
    public Guid CustomerId { get; set; }
    public Guid InvoiceId { get; set; }
    public decimal TotalAmount { get; set; }
    public int InstallmentCount { get; set; }
    public PaymentPlanStatus Status { get; set; } = PaymentPlanStatus.Active;

    public Tenant Tenant { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public Invoice Invoice { get; set; } = null!;
    public ICollection<PaymentPlanInstallment> Installments { get; set; } = new List<PaymentPlanInstallment>();
}

public class PaymentPlanInstallment : BaseEntity
{
    public Guid PaymentPlanId { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Amount { get; set; }
    public InstallmentStatus Status { get; set; } = InstallmentStatus.Pending;
    public DateTime? PaidAt { get; set; }

    public PaymentPlan PaymentPlan { get; set; } = null!;
}
