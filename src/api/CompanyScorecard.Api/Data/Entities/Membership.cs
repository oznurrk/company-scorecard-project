namespace CompanyScorecard.Api.Data.Entities;

public enum MemberRole
{
    Owner,
    Sales,
    Finance,
    Viewer
}

public class Membership
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public Guid OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;
    public MemberRole Role { get; set; }
}
