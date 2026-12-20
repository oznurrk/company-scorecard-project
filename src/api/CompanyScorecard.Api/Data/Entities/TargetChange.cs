namespace CompanyScorecard.Api.Data.Entities;

public class TargetChange
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid TargetId { get; set; }
    public string ActorName { get; set; } = "";
    public decimal OldAmount { get; set; }
    public DateTime ChangedAtUtc { get; set; }
}
