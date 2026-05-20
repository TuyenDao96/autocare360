using GarageManagement.Domain.Enums;

namespace GarageManagement.Domain.Entities;

public class Photo : TenantEntity
{
    public Guid RepairOrderId { get; set; }
    public string Bucket { get; set; } = string.Empty;
    public string ObjectKey { get; set; } = string.Empty;
    public string OriginalFilename { get; set; } = string.Empty;
    public PhotoType Type { get; set; }
    public Guid UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public Tenant Tenant { get; set; } = null!;
    public RepairOrder RepairOrder { get; set; } = null!;
}
