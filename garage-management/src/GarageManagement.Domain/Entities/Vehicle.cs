namespace GarageManagement.Domain.Entities;

public class Vehicle : TenantEntity
{
    public string PlateNumber { get; set; } = string.Empty;
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string? Vin { get; set; }
    public string? Color { get; set; }
    public string? Notes { get; set; }
    public Guid CustomerId { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public ICollection<RepairOrder> RepairOrders { get; set; } = new List<RepairOrder>();
}
