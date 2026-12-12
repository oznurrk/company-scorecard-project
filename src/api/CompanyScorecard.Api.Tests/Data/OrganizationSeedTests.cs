using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Seed;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.Tests.Data;

public class OrganizationSeedTests
{
    [Fact]
    public async Task EnsureDemoOrganizationAsync_CreatesDemoOrganizasyon()
    {
        await using var db = CreateDb();

        await DemoOrganizationSeed.EnsureDemoOrganizationAsync(db);

        var org = await db.Organizations.SingleAsync();
        Assert.Equal(DemoOrganizationSeed.DemoName, org.Name);
        Assert.Equal("Demo Organizasyon", org.Name);
    }

    [Fact]
    public async Task EnsureDemoOrganizationAsync_IsIdempotent()
    {
        await using var db = CreateDb();

        await DemoOrganizationSeed.EnsureDemoOrganizationAsync(db);
        await DemoOrganizationSeed.EnsureDemoOrganizationAsync(db);

        Assert.Equal(1, await db.Organizations.CountAsync());
    }

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}
