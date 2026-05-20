namespace GarageManagement.Domain.Entities;

public class Part : TenantEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal DefaultPrice { get; set; }
    public decimal LowStockThreshold { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public ICollection<StockTransaction> StockTransactions { get; set; } = new List<StockTransaction>();
    public ICollection<BranchStock> BranchStocks { get; set; } = new List<BranchStock>();
    public ICollection<RepairOrderItem> RepairOrderItems { get; set; } = new List<RepairOrderItem>();
}
