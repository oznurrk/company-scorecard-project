namespace CompanyScorecard.Api.Data.Entities;

public class RevenueLine
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid JobId { get; set; }
    public string Period { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "BEKLIYOR";
    public DateOnly? CollectedOn { get; set; }
    public string? Note { get; set; }
}
