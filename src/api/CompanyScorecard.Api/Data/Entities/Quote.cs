namespace CompanyScorecard.Api.Data.Entities;

public class Quote
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid CustomerId { get; set; }
    public string Number { get; set; } = "";
    public string Title { get; set; } = "";
    public DateOnly ValidUntil { get; set; }
    public string Status { get; set; } = "TASLAK";
    public string OwnerName { get; set; } = "";
    public string? LossReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public decimal DraftAmount { get; set; }
    public string DraftScopeNote { get; set; } = "";
}
