using System.Net;
using System.Net.Http.Json;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Tests.Api;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyScorecard.Api.Tests.Identity;

public class RenameAuthorizationTests
{
    [Fact]
    public async Task Owner_CanRenameOrganization()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();
        Assert.Equal(
            HttpStatusCode.OK,
            (await IdentityHttp.RegisterAsync(client, "Ayşe", "ayse@demo.test", "parola123")).StatusCode);

        var response = await client.PatchAsJsonAsync("/api/organization", new { name = "Ayşe Ltd" });
        var body = await IdentityHttp.BodyAsync(response);
        var me = await IdentityHttp.BodyAsync(await client.GetAsync("/api/me"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Ayşe Ltd", body);
        Assert.Contains("Ayşe Ltd", me);
        Assert.DoesNotContain("Demo Organizasyon", me);
    }

    [Theory]
    [InlineData(MemberRole.Viewer)]
    [InlineData(MemberRole.Sales)]
    [InlineData(MemberRole.Finance)]
    public async Task NonOwner_CannotRenameOrganization(MemberRole role)
    {
        await using var factory = new ScorecardApiFactory();
        using var owner = factory.CreateCookieClient();
        Assert.Equal(
            HttpStatusCode.OK,
            (await IdentityHttp.RegisterAsync(owner, "Ayşe", "ayse@demo.test", "parola123")).StatusCode);

        using var client = factory.CreateCookieClient();
        await AddMemberAsync(factory, role, "ekip@demo.test");
        Assert.Equal(HttpStatusCode.OK, (await IdentityHttp.LoginAsync(client, "ekip@demo.test", "parola123")).StatusCode);

        var response = await client.PatchAsJsonAsync("/api/organization", new { name = "Değişmesin" });
        var me = await IdentityHttp.BodyAsync(await owner.GetAsync("/api/me"));

        await IdentityHttp.AssertProblemAsync(response, HttpStatusCode.Forbidden, "FORBIDDEN");
        Assert.Contains("Demo Organizasyon", me);
        Assert.DoesNotContain("Değişmesin", me);
    }

    [Fact]
    public async Task Anonymous_Rename_IsUnauthorized()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();

        var response = await client.PatchAsJsonAsync("/api/organization", new { name = "Ayşe Ltd" });

        await IdentityHttp.AssertProblemAsync(response, HttpStatusCode.Unauthorized, "AUTH_FAILED");
    }

    private static async Task AddMemberAsync(ScorecardApiFactory factory, MemberRole role, string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();
        var demo = db.Organizations.Single(organization => organization.Name == "Demo Organizasyon");
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Name = "Ekip",
            NormalizedEmail = email,
            PasswordHash = "pending"
        };
        user.PasswordHash = hasher.HashPassword(user, "parola123");
        db.Users.Add(user);
        db.Memberships.Add(new Membership
        {
            Id = Guid.NewGuid(),
            User = user,
            OrganizationId = demo.Id,
            Role = role
        });
        await db.SaveChangesAsync();
    }
}
