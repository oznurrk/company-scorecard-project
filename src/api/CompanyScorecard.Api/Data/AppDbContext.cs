using CompanyScorecard.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public bool TenantFilterEnabled { get; set; }
    public Guid CurrentOrganizationId { get; set; }

    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteRevision> QuoteRevisions => Set<QuoteRevision>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<RevenueLine> RevenueLines => Set<RevenueLine>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Target> Targets => Set<Target>();
    public DbSet<TargetChange> TargetChanges => Set<TargetChange>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Organization>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.HasQueryFilter(x => !TenantFilterEnabled || x.Id == CurrentOrganizationId);
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.NormalizedEmail).HasMaxLength(320).IsRequired();
            entity.HasIndex(x => x.NormalizedEmail).IsUnique();
            entity.Property(x => x.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<Membership>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.HasIndex(x => x.UserId).IsUnique();
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            entity.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId);
            entity.HasQueryFilter(x => !TenantFilterEnabled || x.OrganizationId == CurrentOrganizationId);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Contact).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Tags).IsRequired();
            entity.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId);
            entity.HasQueryFilter(x => !TenantFilterEnabled || x.OrganizationId == CurrentOrganizationId);
        });

        modelBuilder.Entity<Quote>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Number).HasMaxLength(16).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(32).IsRequired();
            entity.Property(x => x.OwnerName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.LossReason).HasMaxLength(32);
            entity.Property(x => x.DraftAmount).HasColumnType("numeric");
            entity.Property(x => x.DraftScopeNote).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.OrganizationId, x.Number }).IsUnique();
            entity.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId);
            entity.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
            entity.HasQueryFilter(x => !TenantFilterEnabled || x.OrganizationId == CurrentOrganizationId);
        });

        modelBuilder.Entity<QuoteRevision>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasColumnType("numeric");
            entity.Property(x => x.ScopeNote).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.QuoteId, x.Version }).IsUnique();
            entity.HasOne<Quote>().WithMany().HasForeignKey(x => x.QuoteId);
            entity.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId);
            entity.HasQueryFilter(x => !TenantFilterEnabled || x.OrganizationId == CurrentOrganizationId);
        });

        modelBuilder.Entity<Job>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Number).HasMaxLength(16).IsRequired();
            entity.Property(x => x.QuoteNumber).HasMaxLength(16);
            entity.Property(x => x.Status).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Amount).HasColumnType("numeric");
            entity.HasIndex(x => new { x.OrganizationId, x.Number }).IsUnique();
            entity.HasIndex(x => x.QuoteId).IsUnique();
            entity.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId);
            entity.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
            entity.HasOne<Quote>().WithMany().HasForeignKey(x => x.QuoteId);
            entity.HasQueryFilter(x => !TenantFilterEnabled || x.OrganizationId == CurrentOrganizationId);
        });

        modelBuilder.Entity<RevenueLine>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Period).HasMaxLength(7).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Amount).HasColumnType("numeric");
            entity.Property(x => x.Note).HasMaxLength(200);
            entity.HasIndex(x => new { x.JobId, x.Period }).IsUnique();
            entity.HasOne<Job>().WithMany().HasForeignKey(x => x.JobId);
            entity.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId);
            entity.HasQueryFilter(x => !TenantFilterEnabled || x.OrganizationId == CurrentOrganizationId);
        });

        modelBuilder.Entity<Expense>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Category).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Amount).HasColumnType("numeric");
            entity.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId);
            entity.HasQueryFilter(x => !TenantFilterEnabled || x.OrganizationId == CurrentOrganizationId);
        });

        modelBuilder.Entity<Target>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Period).HasMaxLength(7).IsRequired();
            entity.Property(x => x.Amount).HasColumnType("numeric");
            entity.HasIndex(x => new { x.OrganizationId, x.Period }).IsUnique();
            entity.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId);
            entity.HasQueryFilter(x => !TenantFilterEnabled || x.OrganizationId == CurrentOrganizationId);
        });

        modelBuilder.Entity<TargetChange>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ActorName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.OldAmount).HasColumnType("numeric");
            entity.HasOne<Target>().WithMany().HasForeignKey(x => x.TargetId);
            entity.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId);
            entity.HasQueryFilter(x => !TenantFilterEnabled || x.OrganizationId == CurrentOrganizationId);
        });
    }
}
