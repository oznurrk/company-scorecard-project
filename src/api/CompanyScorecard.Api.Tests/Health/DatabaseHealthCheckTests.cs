using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CompanyScorecard.Api.Tests.Health;

public class DatabaseHealthCheckTests
{
    [Fact]
    public async Task CheckHealthAsync_WhenDatabaseReachable_ReturnsHealthy()
    {
        var check = new DatabaseHealthCheck(new StubConnectivity(true));
        var result = await check.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_WhenDatabaseUnreachable_ReturnsUnhealthy()
    {
        var check = new DatabaseHealthCheck(new StubConnectivity(false));
        var result = await check.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_WhenConnectivityThrows_ReturnsUnhealthy()
    {
        var check = new DatabaseHealthCheck(new ThrowingConnectivity());
        var result = await check.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    private sealed class StubConnectivity(bool canConnect) : IDbConnectivity
    {
        public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(canConnect);
    }

    private sealed class ThrowingConnectivity : IDbConnectivity
    {
        public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("boom");
    }
}
