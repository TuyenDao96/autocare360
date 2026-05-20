using GarageManagement.Application.Interfaces;

namespace GarageManagement.API.Middleware;

/// <summary>
/// Checks plan limits on write operations and returns 402 if the tenant has exceeded their plan limits.
/// </summary>
public class SubscriptionEnforcementMiddleware
{
    private readonly RequestDelegate _next;

    // Maps route path segments to limit type keys understood by ISubscriptionService.CheckLimitAsync
    private static readonly Dictionary<string, string> _routeLimitMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { "branches", "branches" },
        { "users", "users" },
        { "repair-orders", "orders_monthly" },
    };

    private static readonly HashSet<string> _writeMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete,
    };

    public SubscriptionEnforcementMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, ISubscriptionService subscriptionService)
    {
        // Only enforce for authenticated, non-platform-admin, API write requests
        if (!tenantContext.IsAuthenticated
            || tenantContext.IsPlatformAdmin
            || !_writeMethods.Contains(context.Request.Method)
            || !context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        // Skip auth and onboarding endpoints
        if (context.Request.Path.StartsWithSegments("/api/v1/auth")
            || context.Request.Path.StartsWithSegments("/api/v1/register")
            || context.Request.Path.StartsWithSegments("/api/v1/verify-email"))
        {
            await _next(context);
            return;
        }

        var tenantId = tenantContext.TenantId;
        if (tenantId == Guid.Empty)
        {
            await _next(context);
            return;
        }

        // Determine which resource is being created (only POST to collection endpoints counts as "create")
        if (context.Request.Method.Equals(HttpMethods.Post, StringComparison.OrdinalIgnoreCase))
        {
            var limitType = ResolveResourceLimitType(context.Request.Path);
            if (limitType != null)
            {
                var withinLimit = await subscriptionService.CheckLimitAsync(tenantId, limitType);
                if (!withinLimit)
                {
                    context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
                    await context.Response.WriteAsJsonAsync(new { error = "Plan limit reached. Please upgrade your subscription to continue." });
                    return;
                }
            }
        }

        await _next(context);
    }

    private static string? ResolveResourceLimitType(PathString path)
    {
        // Path is like /api/v1/branches, /api/v1/users, /api/v1/repair-orders
        var segments = path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments == null || segments.Length < 3) return null;

        // segments[0] = "api", segments[1] = "v1", segments[2] = resource
        var resource = segments[2];
        return _routeLimitMap.TryGetValue(resource, out var limitType) ? limitType : null;
    }
}
