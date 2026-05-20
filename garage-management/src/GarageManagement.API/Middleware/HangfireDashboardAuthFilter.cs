using Hangfire.Dashboard;
using System.Security.Claims;

namespace GarageManagement.API.Middleware;

public class HangfireDashboardAuthFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        if (!httpContext.User.Identity?.IsAuthenticated ?? true)
            return false;

        var role = httpContext.User.FindFirst("role")?.Value
            ?? httpContext.User.FindFirst(ClaimTypes.Role)?.Value;

        return role == "PlatformAdmin" || role == "SuperAdmin";
    }
}
