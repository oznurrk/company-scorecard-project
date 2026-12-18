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
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Health_WhenDatabaseUnreachable_Returns503()
    {
        await using var factory = new ScorecardApiFactory { CanConnect = false };
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Startup_WithUnreachablePostgres_StaysUpAndHealthReturns503()
    {
        await using var factory = new ScorecardApiFactory
        {
            CanConnect = null,
            ConfigureDb = db => db.UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2")
        };
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Organizations_WithoutLogin_IsNotFound()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/organizations");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

public sealed class ScorecardApiFactory : WebApplicationFactory<Program>
{
    public string DatabaseName { get; } = Guid.NewGuid().ToString();
    public bool? CanConnect { get; init; } = true;
    public Action<DbContextOptionsBuilder>? ConfigureDb { get; init; }

    public HttpClient CreateCookieClient() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
            AllowAutoRedirect = false
        });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options =>
            {
                if (ConfigureDb is not null)
                {
                    ConfigureDb(options);
                }
                else
                {
                    options.UseInMemoryDatabase(DatabaseName);
                }
            });

            if (CanConnect is bool value)
            {
                services.RemoveAll<IDbConnectivity>();
                services.AddScoped<IDbConnectivity>(_ => new StubConnectivity(value));
            }
        });
    }

    private sealed class StubConnectivity(bool canConnect) : IDbConnectivity
    {
        public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(canConnect);
    }
}
