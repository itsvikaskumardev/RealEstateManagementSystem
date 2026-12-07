using Microsoft.Extensions.Diagnostics.HealthChecks;
using RealEstate.Infrastructure.Persistence;

namespace RealEstate.API.Health
{
    public sealed class DatabaseHealthCheck(ApplicationDbContext dbContext) : IHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
                return canConnect
                    ? HealthCheckResult.Healthy("PostgreSQL connection is healthy.")
                    : HealthCheckResult.Unhealthy("Unable to connect to PostgreSQL.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy("PostgreSQL health check failed.", ex);
            }
        }
    }
}
