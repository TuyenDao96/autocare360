namespace GarageManagement.Domain.Entities;

public class Customer : TenantEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<RepairOrder> RepairOrders { get; set; } = new List<RepairOrder>();
}
