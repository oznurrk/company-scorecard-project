using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Data.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.Modules.Identity;

public static class EmailNormalizer
{
    public static string? Normalize(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var trimmed = email.Trim().ToLowerInvariant();
        var at = trimmed.IndexOf('@');
        if (at <= 0 || at != trimmed.LastIndexOf('@') || at == trimmed.Length - 1)
        {
            return null;
        }

        return trimmed;
    }
}

public sealed record RuleFailure(int Status, string Code, string Title);

public sealed record RegisteredAccount(
    Guid UserId,
    string Name,
    Guid OrganizationId,
    string OrganizationName,
    MemberRole Role);

public sealed class RegistrationOutcome
{
    public RegisteredAccount? Account { get; private init; }
    public RuleFailure? Failure { get; private init; }
    public bool Succeeded => Account is not null;

    public static RegistrationOutcome Ok(RegisteredAccount account) => new() { Account = account };

    public static RegistrationOutcome Fail(int status, string code, string title) =>
        new() { Failure = new RuleFailure(status, code, title) };
}

public class RegistrationService(AppDbContext db, IPasswordHasher<AppUser> passwords)
{
    public const string NewOrganizationName = "Yeni kurum";

    public async Task<RegistrationOutcome> RegisterAsync(
        string? name,
        string? email,
        string? password,
        CancellationToken cancellationToken)
    {
        var trimmedName = name?.Trim() ?? "";
        if (trimmedName.Length is 0 or > 200)
        {
            return RegistrationOutcome.Fail(422, "NAME_REQUIRED", "Ad gerekli.");
        }

        var normalized = EmailNormalizer.Normalize(email);
        if (normalized is null)
        {
            return RegistrationOutcome.Fail(422, "EMAIL_FORMAT", "E-posta geçersiz.");
        }

        if (password is null || password.Length < 8 || password.Length > 72)
        {
            return RegistrationOutcome.Fail(422, "PASSWORD_LENGTH", "Parola 8 ile 72 karakter arasında olmalıdır.");
        }

        if (await db.Users.AnyAsync(user => user.NormalizedEmail == normalized, cancellationToken))
        {
            return RegistrationOutcome.Fail(422, "EMAIL_TAKEN", "Bu e-posta ile kayıt olunamaz.");
        }

        var organization = await ResolveOrganizationAsync(cancellationToken);
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Name = trimmedName,
            NormalizedEmail = normalized,
            PasswordHash = "pending"
        };
        user.PasswordHash = passwords.HashPassword(user, password);

        db.Users.Add(user);
        db.Memberships.Add(new Membership
        {
            Id = Guid.NewGuid(),
            User = user,
            Organization = organization,
            Role = MemberRole.Owner
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return RegistrationOutcome.Fail(422, "EMAIL_TAKEN", "Bu e-posta ile kayıt olunamaz.");
        }

        return RegistrationOutcome.Ok(new RegisteredAccount(
            user.Id,
            user.Name,
            organization.Id,
            organization.Name,
            MemberRole.Owner));
    }

    public async Task<RegisteredAccount?> LoginAsync(
        string? email,
        string? password,
        CancellationToken cancellationToken)
    {
        var normalized = EmailNormalizer.Normalize(email);
        if (normalized is null || string.IsNullOrEmpty(password))
        {
            return null;
        }

        var user = await db.Users.SingleOrDefaultAsync(
            candidate => candidate.NormalizedEmail == normalized,
            cancellationToken);
        if (user is null
            || passwords.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        db.TenantFilterEnabled = false;
        Membership? membership;
        try
        {
            var userId = user.Id;
            membership = await db.Memberships
                .Include(item => item.Organization)
                .SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        }
        finally
        {
            db.TenantFilterEnabled = true;
        }

        if (membership?.Organization is null)
        {
            return null;
        }

        return new RegisteredAccount(
            user.Id,
            user.Name,
            membership.OrganizationId,
            membership.Organization.Name,
            membership.Role);
    }

    private async Task<Organization> ResolveOrganizationAsync(CancellationToken cancellationToken)
    {
        db.TenantFilterEnabled = false;
        try
        {
            var demo = await db.Organizations.SingleOrDefaultAsync(
                organization => organization.Name == DemoOrganizationSeed.DemoName,
                cancellationToken);
            var demoHasOwner = false;
            if (demo is not null)
            {
                var demoId = demo.Id;
                demoHasOwner = await db.Memberships.AnyAsync(
                    membership => membership.OrganizationId == demoId && membership.Role == MemberRole.Owner,
                    cancellationToken);
            }

            if (demo is not null && !demoHasOwner)
            {
                return demo;
            }

            if (demo is null)
            {
                demo = new Organization
                {
                    Id = Guid.NewGuid(),
                    Name = DemoOrganizationSeed.DemoName
                };
                db.Organizations.Add(demo);
                return demo;
            }
        }
        finally
        {
            db.TenantFilterEnabled = true;
        }

        var created = new Organization
        {
            Id = Guid.NewGuid(),
            Name = NewOrganizationName
        };
        db.Organizations.Add(created);
        return created;
    }
}
