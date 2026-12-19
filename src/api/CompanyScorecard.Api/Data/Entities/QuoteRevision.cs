namespace CompanyScorecard.Api.Data.Entities;

public class QuoteRevision
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid QuoteId { get; set; }
    public int Version { get; set; }
    public decimal Amount { get; set; }
    public string ScopeNote { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}
