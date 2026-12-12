using CompanyScorecard.Api.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CompanyScorecard.Api.Health;

public class DatabaseHealthCheck(IDbConnectivity connectivity) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (await connectivity.CanConnectAsync(cancellationToken))
            {
                return HealthCheckResult.Healthy("Database reachable");
            }

            return HealthCheckResult.Unhealthy("Database unreachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database unreachable", ex);
        }
    }
}
