namespace CompanyScorecard.Api.Data.Entities;

public class AppUser
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string NormalizedEmail { get; set; }
    public required string PasswordHash { get; set; }
}
