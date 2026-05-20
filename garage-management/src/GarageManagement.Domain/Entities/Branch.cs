namespace GarageManagement.Domain.Entities;

public class Branch : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;

    public Tenant Tenant { get; set; } = null!;
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<RepairOrder> RepairOrders { get; set; } = new List<RepairOrder>();
    public ICollection<StockTransaction> StockTransactions { get; set; } = new List<StockTransaction>();
    public ICollection<BranchStock> BranchStocks { get; set; } = new List<BranchStock>();
}
