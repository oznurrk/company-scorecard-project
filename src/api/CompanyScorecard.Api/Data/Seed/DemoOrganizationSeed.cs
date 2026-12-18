using CompanyScorecard.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.Data.Seed;

public static class DemoOrganizationSeed
{
    public const string DemoName = "Demo Organizasyon";

    public static async Task EnsureDemoOrganizationAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        var previousFilter = db.TenantFilterEnabled;
        db.TenantFilterEnabled = false;
        try
        {
            if (db.Database.IsRelational())
            {
                await db.Database.MigrateAsync(cancellationToken);
            }
            else
            {
                await db.Database.EnsureCreatedAsync(cancellationToken);
            }

            var exists = await db.Organizations.AnyAsync(o => o.Name == DemoName, cancellationToken);
            if (exists)
            {
                return;
            }

            db.Organizations.Add(new Organization
            {
                Id = Guid.NewGuid(),
                Name = DemoName
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            db.TenantFilterEnabled = previousFilter;
        }
    }
}
