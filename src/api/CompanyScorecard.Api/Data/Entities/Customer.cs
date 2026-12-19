namespace CompanyScorecard.Api.Data.Entities;

public class Customer
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public string Name { get; set; } = "";
    public string Contact { get; set; } = "";
    public string Tags { get; set; } = "";
}
