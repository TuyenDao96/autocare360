using GarageManagement.Application.Interfaces;

namespace GarageManagement.API.Middleware;

/// <summary>
/// Checks plan feature flags and returns 403 if the tenant's plan does not include the feature
/// required for the requested route.
/// </summary>
public class FeatureFlagMiddleware
{
    private readonly RequestDelegate _next;

    // Maps route path prefixes to feature flag names stored in the plan's FeaturesJson
    private static readonly Dictionary<string, string> _routeFeatureMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { "/api/v1/appointments", "appointments" },
        { "/api/v1/zalo", "zalo_integration" },
        { "/api/v1/maintenance-rules", "maintenance_reminders" },
        { "/api/v1/payment-plans", "payment_plans" },
        { "/api/v1/reports", "reports" },
    };

    public FeatureFlagMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, ISubscriptionService subscriptionService)
    {
        // Only enforce for authenticated, non-platform-admin, API requests
        if (!tenantContext.IsAuthenticated
            || tenantContext.IsPlatformAdmin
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

        var featureName = ResolveFeatureName(context.Request.Path);
        if (featureName != null)
        {
            var hasFeature = await subscriptionService.HasFeatureAsync(tenantId, featureName);
            if (!hasFeature)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { error = $"Feature '{featureName}' is not available on your current plan." });
                return;
            }
        }

        await _next(context);
    }

    private static string? ResolveFeatureName(PathString path)
    {
        foreach (var (prefix, feature) in _routeFeatureMap)
        {
            if (path.StartsWithSegments(prefix))
                return feature;
        }
        return null;
    }
}
