using GarageManagement.Application.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GarageManagement.API.Middleware;

public class MinioHealthCheck : IHealthCheck
{
    private readonly IMinioService _minioService;

    public MinioHealthCheck(IMinioService minioService)
    {
        _minioService = minioService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await _minioService.EnsureBucketExistsAsync("health-check-probe");
            return HealthCheckResult.Healthy("MinIO is reachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("MinIO is not reachable", ex);
        }
    }
}
