using GarageManagement.Domain.Enums;

namespace GarageManagement.Domain.Entities;

public class ZaloOaConfig : TenantEntity
{
    public string OaId { get; set; } = string.Empty;
    public string AccessTokenEncrypted { get; set; } = string.Empty;
    public string RefreshTokenEncrypted { get; set; } = string.Empty;
    public DateTime TokenExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;

    public Tenant Tenant { get; set; } = null!;
}

public class ZaloMessageLog : TenantEntity
{
    public Guid? CustomerId { get; set; }
    public string MessageType { get; set; } = string.Empty;
    public string? TemplateData { get; set; }
    public ZaloMessageStatus Status { get; set; } = ZaloMessageStatus.Queued;
    public DateTime? SentAt { get; set; }
    public string? ErrorMessage { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public Customer? Customer { get; set; }
}
