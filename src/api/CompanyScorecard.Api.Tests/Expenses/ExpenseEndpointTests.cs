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

namespace CompanyScorecard.Api.Tests.Expenses;

public class ExpenseEndpointTests
{
    [Fact]
    public async Task Owner_CreatesExpense_EmptyPastFutureAndSameDay()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");

        var empty = await client.PostAsJsonAsync("/api/expenses", Body("", "Kira", "1000"));
        Assert.Equal(HttpStatusCode.Created, empty.StatusCode);
        var emptyBody = JsonDocument.Parse(await empty.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(JsonValueKind.String, emptyBody.GetProperty("amount").ValueKind);
        Assert.Equal("1000", emptyBody.GetProperty("amount").GetString());
        Assert.Equal("2026-12-19", emptyBody.GetProperty("date").GetString());
        Assert.Equal("Kira", emptyBody.GetProperty("category").GetString());

        factory.Clock.Now = factory.Clock.Now.AddSeconds(1);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/expenses", Body("2026-11-01", "Maaş", "1"))).StatusCode);
        factory.Clock.Now = factory.Clock.Now.AddSeconds(1);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/expenses", Body("2027-01-15", "Yazılım", "999999999"))).StatusCode);
        factory.Clock.Now = factory.Clock.Now.AddSeconds(1);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/expenses", Body("2026-12-19", "Pazarlama", "1.000"))).StatusCode);
        factory.Clock.Now = factory.Clock.Now.AddSeconds(1);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/expenses", Body("2026-12-19", "Diğer", "2000"))).StatusCode);

        var listed = JsonDocument.Parse(await client.GetStringAsync("/api/expenses")).RootElement;
        Assert.Equal(5, listed.GetArrayLength());
        Assert.Equal("2027-01-15", listed[0].GetProperty("date").GetString());
        Assert.Equal("Diğer", listed[1].GetProperty("category").GetString());
        Assert.Equal("2000", listed[1].GetProperty("amount").GetString());
        Assert.Equal("Pazarlama", listed[2].GetProperty("category").GetString());
        Assert.Equal("1000", listed[2].GetProperty("amount").GetString());

        factory.Clock.Now = DateTimeOffset.Parse("2026-12-19T22:00:00Z");
        var overnight = await client.PostAsJsonAsync("/api/expenses", Body("", "Kira", "1500"));
        Assert.Equal(HttpStatusCode.Created, overnight.StatusCode);
        Assert.Equal("2026-12-20", JsonDocument.Parse(await overnight.Content.ReadAsStringAsync()).RootElement.GetProperty("date").GetString());
    }

    [Fact]
    public async Task Create_RejectsInvalidAmountDateAndCategory_LeavesCount()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var before = ExpenseCount(factory);

        await AssertRejected(client, Body("2026-12-19", "Kira", "0"));
        await AssertRejected(client, Body("2026-12-19", "Kira", "10,5"));
        await AssertRejected(client, Body("2026-12-19", "Kira", "10.5"));
        await AssertRejected(client, Body("2026-12-19", "Kira", "1000000000"));
        await AssertRejected(client, Body("2026-02-31", "Kira", "1000"));
        await AssertRejected(client, Body("2026-12-19", "Ofis", "1000"));
        Assert.Equal(before, ExpenseCount(factory));
        Assert.Equal(0, JsonDocument.Parse(await client.GetStringAsync("/api/expenses")).RootElement.GetArrayLength());
    }

    [Fact]
    public async Task Owner_UpdatesExpense_AndRejectsInvalidKeepingOldValues()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var created = await client.PostAsJsonAsync("/api/expenses", Body("2026-12-10", "Kira", "1000"));
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        var updated = await client.PostAsJsonAsync($"/api/expenses/{id}", Body("2026-12-11", "Maaş", "2500"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var listed = JsonDocument.Parse(await client.GetStringAsync("/api/expenses")).RootElement;
        Assert.Equal("2026-12-11", listed[0].GetProperty("date").GetString());
        Assert.Equal("Maaş", listed[0].GetProperty("category").GetString());
        Assert.Equal("2500", listed[0].GetProperty("amount").GetString());

        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync($"/api/expenses/{id}", Body("2026-12-11", "Maaş", "0")),
            HttpStatusCode.UnprocessableEntity,
            "AMOUNT_INVALID");
        var same = JsonDocument.Parse(await client.GetStringAsync("/api/expenses")).RootElement[0];
        Assert.Equal("2026-12-11", same.GetProperty("date").GetString());
        Assert.Equal("Maaş", same.GetProperty("category").GetString());
        Assert.Equal("2500", same.GetProperty("amount").GetString());
    }

    [Fact]
    public async Task Finance_Writes_SalesAndViewer_ReadOnly()
    {
        await using var factory = new QuoteApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Sales, "satis@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Finance, "finans@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Viewer, "izle@demo.test");

        using var finance = await LoginAsync(factory, "finans@demo.test");
        var created = await finance.PostAsJsonAsync("/api/expenses", Body("2026-12-19", "Kira", "1800"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsJsonAsync($"/api/expenses/{id}", Body("2026-12-18", "Maaş", "1900"))).StatusCode);

        foreach (var email in new[] { "satis@demo.test", "izle@demo.test" })
        {
            using var client = await LoginAsync(factory, email);
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsJsonAsync("/api/expenses", Body("2026-12-19", "Kira", "1000")),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsJsonAsync($"/api/expenses/{id}", Body("2026-12-19", "Kira", "1000")),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            var line = JsonDocument.Parse(await client.GetStringAsync("/api/expenses")).RootElement[0];
            Assert.Equal("2026-12-18", line.GetProperty("date").GetString());
            Assert.Equal("Maaş", line.GetProperty("category").GetString());
            Assert.Equal("1900", line.GetProperty("amount").GetString());
        }
    }

    [Fact]
    public async Task OtherOrganization_CannotSeeOrChangeExpense()
    {
        await using var factory = new QuoteApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        using var other = await RegisterAsync(factory, "veli@diger.test");
        var created = await owner.PostAsJsonAsync("/api/expenses", Body("2026-12-19", "Kira", "1000"));
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        Assert.Equal(0, JsonDocument.Parse(await other.GetStringAsync("/api/expenses")).RootElement.GetArrayLength());
        await IdentityHttp.AssertProblemAsync(
            await other.PostAsJsonAsync($"/api/expenses/{id}", Body("2026-12-18", "Maaş", "2000")),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        var kept = JsonDocument.Parse(await owner.GetStringAsync("/api/expenses")).RootElement[0];
        Assert.Equal("2026-12-19", kept.GetProperty("date").GetString());
        Assert.Equal("Kira", kept.GetProperty("category").GetString());
        Assert.Equal("1000", kept.GetProperty("amount").GetString());
    }

    [Fact]
    public async Task Anonymous_ListAndCreate_AreUnauthorized()
    {
        await using var factory = new QuoteApiFactory();
        using var client = factory.CreateCookieClient();
        await IdentityHttp.AssertProblemAsync(
            await client.GetAsync("/api/expenses"),
            HttpStatusCode.Unauthorized,
            "AUTH_FAILED");
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync("/api/expenses", Body("2026-12-19", "Kira", "1000")),
            HttpStatusCode.Unauthorized,
            "AUTH_FAILED");
    }

    private static object Body(string date, string category, string amount) => new { date, category, amount };

    private static async Task AssertRejected(HttpClient client, object body)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PostAsJsonAsync("/api/expenses", body)).StatusCode);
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

    private static int ExpenseCount(QuoteApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TenantFilterEnabled = false;
        return db.Expenses.Count();
    }
}
