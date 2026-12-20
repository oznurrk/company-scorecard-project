using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Tests.Identity;
using CompanyScorecard.Api.Tests.Quotes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyScorecard.Api.Tests.Targets;

public class TargetEndpointTests
{
    [Fact]
    public async Task Owner_CreatesTarget_PastFutureBoundsAndThousandSeparator()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");

        var past = await client.PostAsJsonAsync("/api/targets", Body("2026-11", "1"));
        Assert.Equal(HttpStatusCode.Created, past.StatusCode);
        var pastBody = JsonDocument.Parse(await past.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(JsonValueKind.String, pastBody.GetProperty("amount").ValueKind);
        Assert.Equal("1", pastBody.GetProperty("amount").GetString());
        Assert.Equal("2026-11", pastBody.GetProperty("period").GetString());
        var pastId = pastBody.GetProperty("id").GetGuid();
        Assert.Equal(0, JsonDocument.Parse(await client.GetStringAsync($"/api/targets/{pastId}/history")).RootElement.GetArrayLength());

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/targets", Body("2027-01", "999999999"))).StatusCode);
        var thousand = await client.PostAsJsonAsync("/api/targets", Body("2026-12", "1.000"));
        Assert.Equal(HttpStatusCode.Created, thousand.StatusCode);
        var thousandBody = JsonDocument.Parse(await thousand.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(JsonValueKind.String, thousandBody.GetProperty("amount").ValueKind);
        Assert.Equal("1000", thousandBody.GetProperty("amount").GetString());

        var listed = JsonDocument.Parse(await client.GetStringAsync("/api/targets")).RootElement;
        Assert.Equal(3, listed.GetArrayLength());
        Assert.Equal("2027-01", listed[0].GetProperty("period").GetString());
        Assert.Equal("999999999", listed[0].GetProperty("amount").GetString());
        Assert.Equal("2026-12", listed[1].GetProperty("period").GetString());
        Assert.Equal("1000", listed[1].GetProperty("amount").GetString());
        Assert.Equal("2026-11", listed[2].GetProperty("period").GetString());
        Assert.Equal("1", listed[2].GetProperty("amount").GetString());
    }

    [Fact]
    public async Task Create_RejectsInvalidPeriodAmountAndDuplicate_LeavesCount()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/targets", Body("2026-12", "1000"))).StatusCode);
        var before = TargetCount(factory);

        await AssertRejected(client, Body("2026-11", "0"));
        await AssertRejected(client, Body("2026-11", "10,5"));
        await AssertRejected(client, Body("2026-11", "10.5"));
        await AssertRejected(client, Body("2026-11", "1000000000"));
        await AssertRejected(client, Body("", "1000"));
        await AssertRejected(client, Body("2026-13", "1000"));
        await AssertRejected(client, Body("2026-00", "1000"));
        await AssertRejected(client, Body("2026-1", "1000"));
        await AssertRejected(client, Body("2026/12", "1000"));
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync("/api/targets", Body("2026-12", "2000")),
            HttpStatusCode.UnprocessableEntity,
            "PERIOD_TAKEN");
        Assert.Equal(before, TargetCount(factory));
        var listed = JsonDocument.Parse(await client.GetStringAsync("/api/targets")).RootElement;
        Assert.Equal(1, listed.GetArrayLength());
        Assert.Equal("2026-12", listed[0].GetProperty("period").GetString());
        Assert.Equal("1000", listed[0].GetProperty("amount").GetString());
    }

    [Fact]
    public async Task Owner_UpdatesAmount_HistoryIstanbulNameAndOrder()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var created = await client.PostAsJsonAsync("/api/targets", Body("2026-12", "1000"));
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        factory.Clock.Now = DateTimeOffset.Parse("2026-12-19T22:00:00Z");
        var updated = await client.PostAsJsonAsync($"/api/targets/{id}", Amount("2500"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var listed = JsonDocument.Parse(await client.GetStringAsync("/api/targets")).RootElement[0];
        Assert.Equal("2026-12", listed.GetProperty("period").GetString());
        Assert.Equal("2500", listed.GetProperty("amount").GetString());

        var historyJson = await client.GetStringAsync($"/api/targets/{id}/history");
        Assert.DoesNotContain("ayse@demo.test", historyJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@", historyJson, StringComparison.Ordinal);
        var history = JsonDocument.Parse(historyJson).RootElement;
        Assert.Equal(1, history.GetArrayLength());
        Assert.Equal("Ayşe", history[0].GetProperty("actorName").GetString());
        Assert.Equal("2026-12-20", history[0].GetProperty("changedOn").GetString());
        Assert.Equal("01:00", history[0].GetProperty("changedAt").GetString());
        Assert.Equal(JsonValueKind.String, history[0].GetProperty("oldAmount").ValueKind);
        Assert.Equal("1000", history[0].GetProperty("oldAmount").GetString());

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/targets/{id}", Amount("2500"))).StatusCode);
        Assert.Equal(1, JsonDocument.Parse(await client.GetStringAsync($"/api/targets/{id}/history")).RootElement.GetArrayLength());

        factory.Clock.Now = factory.Clock.Now.AddSeconds(1);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/targets/{id}", Amount("3000"))).StatusCode);
        var later = JsonDocument.Parse(await client.GetStringAsync($"/api/targets/{id}/history")).RootElement;
        Assert.Equal(2, later.GetArrayLength());
        Assert.Equal("2500", later[0].GetProperty("oldAmount").GetString());
        Assert.Equal("1000", later[1].GetProperty("oldAmount").GetString());
        Assert.Equal("3000", JsonDocument.Parse(await client.GetStringAsync("/api/targets")).RootElement[0].GetProperty("amount").GetString());

        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync($"/api/targets/{id}", Amount("0")),
            HttpStatusCode.UnprocessableEntity,
            "AMOUNT_INVALID");
        var kept = JsonDocument.Parse(await client.GetStringAsync("/api/targets")).RootElement[0];
        Assert.Equal("2026-12", kept.GetProperty("period").GetString());
        Assert.Equal("3000", kept.GetProperty("amount").GetString());
        Assert.Equal(2, JsonDocument.Parse(await client.GetStringAsync($"/api/targets/{id}/history")).RootElement.GetArrayLength());
    }

    [Fact]
    public async Task FinanceSalesAndViewer_ReadOnly()
    {
        await using var factory = new QuoteApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Sales, "satis@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Finance, "finans@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Viewer, "izle@demo.test");

        var created = await owner.PostAsJsonAsync("/api/targets", Body("2026-12", "1000"));
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
        factory.Clock.Now = DateTimeOffset.Parse("2026-12-19T22:00:00Z");
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync($"/api/targets/{id}", Amount("1800"))).StatusCode);

        foreach (var email in new[] { "finans@demo.test", "satis@demo.test", "izle@demo.test" })
        {
            using var client = await LoginAsync(factory, email);
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsJsonAsync("/api/targets", Body("2026-11", "1000")),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsJsonAsync($"/api/targets/{id}", Amount("2000")),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            var line = JsonDocument.Parse(await client.GetStringAsync("/api/targets")).RootElement[0];
            Assert.Equal("2026-12", line.GetProperty("period").GetString());
            Assert.Equal("1800", line.GetProperty("amount").GetString());
            var change = JsonDocument.Parse(await client.GetStringAsync($"/api/targets/{id}/history")).RootElement[0];
            Assert.Equal("Ayşe", change.GetProperty("actorName").GetString());
            Assert.Equal("1000", change.GetProperty("oldAmount").GetString());
        }
    }

    [Fact]
    public async Task OtherOrganization_CannotSeeOrChangeTarget()
    {
        await using var factory = new QuoteApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        using var other = await RegisterAsync(factory, "veli@diger.test");
        var created = await owner.PostAsJsonAsync("/api/targets", Body("2026-12", "1000"));
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
        factory.Clock.Now = DateTimeOffset.Parse("2026-12-19T22:00:00Z");
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync($"/api/targets/{id}", Amount("1500"))).StatusCode);

        Assert.Equal(0, JsonDocument.Parse(await other.GetStringAsync("/api/targets")).RootElement.GetArrayLength());
        await IdentityHttp.AssertProblemAsync(
            await other.GetAsync($"/api/targets/{id}/history"),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        await IdentityHttp.AssertProblemAsync(
            await other.PostAsJsonAsync($"/api/targets/{id}", Amount("2000")),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        var kept = JsonDocument.Parse(await owner.GetStringAsync("/api/targets")).RootElement[0];
        Assert.Equal("2026-12", kept.GetProperty("period").GetString());
        Assert.Equal("1500", kept.GetProperty("amount").GetString());
        Assert.Equal("1000", JsonDocument.Parse(await owner.GetStringAsync($"/api/targets/{id}/history")).RootElement[0].GetProperty("oldAmount").GetString());
    }

    [Fact]
    public async Task Anonymous_ListAndCreate_AreUnauthorized()
    {
        await using var factory = new QuoteApiFactory();
        using var client = factory.CreateCookieClient();
        await IdentityHttp.AssertProblemAsync(
            await client.GetAsync("/api/targets"),
            HttpStatusCode.Unauthorized,
            "AUTH_FAILED");
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync("/api/targets", Body("2026-12", "1000")),
            HttpStatusCode.Unauthorized,
            "AUTH_FAILED");
    }

    private static object Body(string period, string amount) => new { period, amount };

    private static object Amount(string amount) => new { amount };

    private static async Task AssertRejected(HttpClient client, object body)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PostAsJsonAsync("/api/targets", body)).StatusCode);
    }

    private static async Task<HttpClient> RegisterAsync(QuoteApiFactory factory, string email)
    {
        var client = factory.CreateCookieClient();
        var response = await IdentityHttp.RegisterAsync(client, "Ayşe", email, "parola123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private static async Task<HttpClient> LoginAsync(QuoteApiFactory factory, string email)
    {
        var client = factory.CreateCookieClient();
        var response = await IdentityHttp.LoginAsync(client, email, "parola123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private static async Task AddMemberAsync(QuoteApiFactory factory, string ownerEmail, MemberRole role, string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();
        db.TenantFilterEnabled = false;
        var owner = db.Users.Single(user => user.NormalizedEmail == ownerEmail);
        var organizationId = db.Memberships.Single(membership => membership.UserId == owner.Id).OrganizationId;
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
            OrganizationId = organizationId,
            Role = role
        });
        await db.SaveChangesAsync();
    }

    private static int TargetCount(QuoteApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TenantFilterEnabled = false;
        return db.Targets.Count();
    }
}
