namespace CompanyScorecard.Api.Data;

public class EfDbConnectivity(AppDbContext db) : IDbConnectivity
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default) =>
        db.Database.CanConnectAsync(cancellationToken);
}
