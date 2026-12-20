namespace CompanyScorecard.Api.Data.Entities;

public class Expense
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public DateOnly Date { get; set; }
    public string Category { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
