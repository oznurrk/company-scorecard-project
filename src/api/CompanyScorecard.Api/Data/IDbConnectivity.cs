namespace CompanyScorecard.Api.Data;

public interface IDbConnectivity
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken = default);
}
