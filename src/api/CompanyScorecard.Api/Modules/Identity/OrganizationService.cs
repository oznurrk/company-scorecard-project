using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.Modules.Identity;

public sealed record MemberView(string Name, string Email);

public sealed record SessionView(
    string Name,
    MemberRole Role,
    string? OrganizationName,
    IReadOnlyList<string> OrganizationNames,
    IReadOnlyList<MemberView> Members);

public sealed class RenameOutcome
{
    public int Status { get; private init; }
    public string? OrganizationName { get; private init; }
    public RuleFailure? Failure { get; private init; }

    public static RenameOutcome Ok(string organizationName) =>
        new() { Status = 200, OrganizationName = organizationName };

    public static RenameOutcome StatusOnly(int status) => new() { Status = status };

    public static RenameOutcome Fail(int status, string code, string title) =>
        new() { Status = status, Failure = new RuleFailure(status, code, title) };
}

public class OrganizationService(AppDbContext db)
{
    public async Task<SessionView?> ReadSessionAsync(Guid userId, CancellationToken cancellationToken)
    {
        var organizations = await db.Organizations.AsNoTracking().ToListAsync(cancellationToken);
        var memberships = await db.Memberships.AsNoTracking()
            .Include(membership => membership.User)
            .ToListAsync(cancellationToken);

        var mine = memberships.FirstOrDefault(membership => membership.UserId == userId);
        if (mine is null || organizations.Count == 0)
        {
            return null;
        }

        return new SessionView(
            mine.User.Name,
            mine.Role,
            organizations.Count == 1 ? organizations[0].Name : null,
            organizations.Select(organization => organization.Name).ToArray(),
            memberships.Select(membership => new MemberView(membership.User.Name, membership.User.NormalizedEmail)).ToArray());
    }

    public async Task<RenameOutcome> RenameAsync(Guid userId, string? name, CancellationToken cancellationToken)
    {
        var organizations = await db.Organizations.ToListAsync(cancellationToken);
        var memberships = await db.Memberships.ToListAsync(cancellationToken);
        var mine = memberships.FirstOrDefault(membership => membership.UserId == userId);
        if (mine is null || organizations.Count != 1)
        {
            return RenameOutcome.StatusOnly(401);
        }

        if (mine.Role != MemberRole.Owner)
        {
            return RenameOutcome.StatusOnly(403);
        }

        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length is 0 or > 200)
        {
            return RenameOutcome.Fail(422, "NAME_REQUIRED", "Kurum adı gerekli.");
        }

        organizations[0].Name = trimmed;
        await db.SaveChangesAsync(cancellationToken);
        return RenameOutcome.Ok(trimmed);
    }
}
