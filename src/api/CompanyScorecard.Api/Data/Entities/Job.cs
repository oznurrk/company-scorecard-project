namespace CompanyScorecard.Api.Data.Entities;

public class Job
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? QuoteId { get; set; }
    public string? QuoteNumber { get; set; }
    public string Number { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "AKTİF";
    public DateTime CreatedAtUtc { get; set; }
}
