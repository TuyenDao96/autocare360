using GarageManagement.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace GarageManagement.Infrastructure.Services;

public class TenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public bool IsPlatformAdmin => Role == "PlatformAdmin";

    public Guid TenantId
    {
        get
        {
            var claim = User?.FindFirst("tenant_id")?.Value;
            return claim != null && Guid.TryParse(claim, out var id) ? id : Guid.Empty;
        }
    }

    public Guid UserId
    {
        get
        {
            var claim = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User?.FindFirst("sub")?.Value;
            return claim != null ? Guid.Parse(claim) : Guid.Empty;
        }
    }

    public Guid? BranchId
    {
        get
        {
            var claim = User?.FindFirst("branch_id")?.Value;
            return claim != null ? Guid.Parse(claim) : null;
        }
    }

    public string Role => User?.FindFirst(ClaimTypes.Role)?.Value
        ?? User?.FindFirst("role")?.Value
        ?? string.Empty;
}
