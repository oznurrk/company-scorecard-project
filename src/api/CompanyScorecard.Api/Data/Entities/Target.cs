namespace CompanyScorecard.Api.Data.Entities;

public class Target
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public string Period { get; set; } = "";
    public decimal Amount { get; set; }
}
