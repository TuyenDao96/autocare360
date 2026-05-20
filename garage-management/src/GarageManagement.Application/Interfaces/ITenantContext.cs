namespace GarageManagement.Application.Interfaces;

public interface ITenantContext
{
    Guid TenantId { get; }
    Guid UserId { get; }
    Guid? BranchId { get; }
    string Role { get; }
    bool IsAuthenticated { get; }
    bool IsPlatformAdmin { get; }
}
