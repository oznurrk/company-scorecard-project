using System.Net;
using CompanyScorecard.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CompanyScorecard.Api.Tests.Api;

public class ApiEndpointTests
{
    [Fact]
    public async Task Health_WhenDatabaseReachable_Returns200()
    {
        await using var factory = new SkeletonFactory(db => db.UseInMemoryDatabase(Guid.NewGuid().ToString()), canConnect: true);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Health_WhenDatabaseUnreachable_Returns503()
    {
        await using var factory = new SkeletonFactory(db => db.UseInMemoryDatabase(Guid.NewGuid().ToString()), canConnect: false);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Startup_WithUnreachablePostgres_StaysUpAndHealthReturns503()
    {
        await using var factory = new SkeletonFactory(
            db => db.UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2"),
            canConnect: null);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Organizations_WithoutLogin_ReturnsDemoOrganizasyon()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var factory = new SkeletonFactory(db => db.UseInMemoryDatabase(dbName), canConnect: true);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/organizations");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Demo Organizasyon", body);
    }

    private sealed class SkeletonFactory(Action<DbContextOptionsBuilder> configureDb, bool? canConnect)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(configureDb);

                if (canConnect is bool value)
                {
                    services.RemoveAll<IDbConnectivity>();
                    services.AddScoped<IDbConnectivity>(_ => new StubConnectivity(value));
                }
            });
        }
    }

    private sealed class StubConnectivity(bool canConnect) : IDbConnectivity
    {
        public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(canConnect);
    }
}
