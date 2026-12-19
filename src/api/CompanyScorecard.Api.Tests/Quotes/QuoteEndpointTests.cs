using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Tests.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CompanyScorecard.Api.Tests.Quotes;

public class QuoteEndpointTests
{
    private const string Today = "2026-12-19";
    private const string Yesterday = "2026-12-18";

    [Fact]
    public async Task Owner_CreatesDraft_AmountIsJsonString()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");

        var created = await client.PostAsJsonAsync("/api/quotes", Draft(customerId, "Cephe", "1000"));

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadAsStringAsync();
        var root = JsonDocument.Parse(body).RootElement;
        Assert.Equal(JsonValueKind.String, root.GetProperty("amount").ValueKind);
        Assert.Equal("1000", root.GetProperty("amount").GetString());
        Assert.StartsWith("TKF-2026-", root.GetProperty("number").GetString());
        Assert.Equal("Cephe", root.GetProperty("title").GetString());
        Assert.Equal("TASLAK", root.GetProperty("status").GetString());
        Assert.Equal("Ada Ltd", root.GetProperty("customerName").GetString());
        Assert.Equal("Ayşe", root.GetProperty("ownerName").GetString());
        Assert.Equal(0, root.GetProperty("ageDays").GetInt32());
    }

    [Fact]
    public async Task InvalidDrafts_RejectAndLeaveCount()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        using var other = await RegisterAsync(factory, "veli@diger.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var foreignId = await CreateCustomerAsync(other, "Yabanci");
        var before = Count(factory);

        await AssertRejectedAsync(client, Draft(customerId, "", "1000"), "TITLE_REQUIRED");
        await AssertRejectedAsync(client, Draft(customerId, "   ", "1000"), "TITLE_REQUIRED");
        await AssertRejectedAsync(client, Draft(customerId, new string('a', 201), "1000"), "TITLE_REQUIRED");
        await AssertRejectedAsync(client, Draft(customerId, "Cephe", "0"), "AMOUNT_INVALID");
        await AssertRejectedAsync(client, Draft(customerId, "Cephe", "10,5"), "AMOUNT_INVALID");
        await AssertRejectedAsync(client, Draft(customerId, "Cephe", "1000000000"), "AMOUNT_INVALID");
        await AssertRejectedAsync(client, Draft(customerId, "Cephe", "1000", Yesterday), "VALIDITY_PAST");
        await AssertRejectedAsync(client, Draft(customerId, "Cephe", "1000", ""), "VALIDITY_REQUIRED");
        await AssertRejectedAsync(client, Draft(customerId, "Cephe", "1000", "19.12.2026"), "VALIDITY_REQUIRED");
        await AssertRejectedAsync(client, Draft(customerId, "Cephe", "1000", Today, new string('n', 501)), "SCOPE_INVALID");
        await AssertRejectedAsync(client, Draft(null, "Cephe", "1000"), "CUSTOMER_REQUIRED");
        await AssertRejectedAsync(client, Draft(foreignId, "Cephe", "1000"), "CUSTOMER_REQUIRED");

        Assert.Equal(before, Count(factory));

        var accepted = await client.PostAsJsonAsync("/api/quotes", Draft(customerId, "Cephe", "1.000"));
        Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);
        var amount = JsonDocument.Parse(await accepted.Content.ReadAsStringAsync()).RootElement.GetProperty("amount");
        Assert.Equal(JsonValueKind.String, amount.ValueKind);
        Assert.Equal("1000", amount.GetString());
    }

    [Fact]
    public async Task DraftPatch_ChangesRow_PastValidityAndSentPatch_LeaveRow()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var quote = await CreateQuoteAsync(client, customerId, "Cephe", "1000");

        var patched = await client.PatchAsJsonAsync($"/api/quotes/{quote.Id}", Draft(customerId, "Yeni cephe", "2500"));
        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);
        Assert.Equal("2500", StoredAmount(factory, quote.Id));
        Assert.Equal(0, RevisionCount(factory, quote.Id));
        Assert.Contains("2500", await client.GetStringAsync("/api/quotes") ?? "");

        await IdentityHttp.AssertProblemAsync(
            await client.PatchAsJsonAsync($"/api/quotes/{quote.Id}", Draft(customerId, "Eski", "2500", Yesterday)),
            HttpStatusCode.UnprocessableEntity,
            "VALIDITY_PAST");
        Assert.Equal("Yeni cephe", StoredTitle(factory, quote.Id));
        Assert.Equal("2500", StoredAmount(factory, quote.Id));

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/quotes/{quote.Id}/send", null)).StatusCode);
        Assert.Equal(1, RevisionCount(factory, quote.Id));
        Assert.Equal("2500", RevisionAmount(factory, quote.Id, 0));

        await IdentityHttp.AssertProblemAsync(
            await client.PatchAsJsonAsync($"/api/quotes/{quote.Id}", Draft(customerId, "Bozuk", "9")),
            HttpStatusCode.UnprocessableEntity,
            "QUOTE_NOT_DRAFT");
        Assert.Equal("Yeni cephe", StoredTitle(factory, quote.Id));
    }

    [Fact]
    public async Task SendRevisionAndResend_KeepOldRevision()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var quote = await CreateQuoteAsync(client, customerId, "Cephe", "1000");

        var sent = await client.PostAsync($"/api/quotes/{quote.Id}/send", null);
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        Assert.Equal("GÖNDERİLDİ", StatusOf(sent));

        var revised = await client.PostAsJsonAsync($"/api/quotes/{quote.Id}/revisions", new { amount = "1800", scopeNote = "ek" });
        Assert.Equal(HttpStatusCode.OK, revised.StatusCode);
        Assert.Equal("REVİZYONDA", StatusOf(revised));
        Assert.Equal("1000", RevisionAmount(factory, quote.Id, 0));
        Assert.Equal("1800", RevisionAmount(factory, quote.Id, 1));

        var revisions = JsonDocument.Parse(await client.GetStringAsync($"/api/quotes/{quote.Id}/revisions") ?? "[]").RootElement;
        Assert.Equal(2, revisions.GetArrayLength());
        Assert.Equal("1000", revisions[0].GetProperty("amount").GetString());
        Assert.Equal("1800", revisions[1].GetProperty("amount").GetString());
        Assert.True(revisions[1].GetProperty("current").GetBoolean());

        var resent = await client.PostAsync($"/api/quotes/{quote.Id}/send", null);
        Assert.Equal(HttpStatusCode.OK, resent.StatusCode);
        Assert.Equal("GÖNDERİLDİ", StatusOf(resent));
        Assert.Equal("1000", RevisionAmount(factory, quote.Id, 0));
    }

    [Fact]
    public async Task ExpiredDraft_CannotBeSent()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var quote = await CreateQuoteAsync(client, customerId, "Cephe", "1000");
        factory.Clock.Now = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

        await IdentityHttp.AssertProblemAsync(
            await client.PostAsync($"/api/quotes/{quote.Id}/send", null),
            HttpStatusCode.UnprocessableEntity,
            "VALIDITY_PAST");
        Assert.Equal("TASLAK", StoredStatus(factory, quote.Id));
        Assert.Equal(0, RevisionCount(factory, quote.Id));
    }

    [Fact]
    public async Task LoseAndWithdraw_LeaveOpenList()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var draft = await CreateQuoteAsync(client, customerId, "Taslak", "1000");
        var sent = await CreateQuoteAsync(client, customerId, "Giden", "2000");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/quotes/{sent.Id}/send", null)).StatusCode);
        var other = await CreateQuoteAsync(client, customerId, "Vazgec", "3000");

        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync($"/api/quotes/{draft.Id}/lose", new { reason = "fiyat" }),
            HttpStatusCode.UnprocessableEntity,
            "QUOTE_NOT_LOSEABLE");
        Assert.Equal("TASLAK", StoredStatus(factory, draft.Id));

        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync($"/api/quotes/{sent.Id}/lose", new { reason = "" }),
            HttpStatusCode.UnprocessableEntity,
            "LOSS_REASON_REQUIRED");
        Assert.Equal("GÖNDERİLDİ", StoredStatus(factory, sent.Id));

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/quotes/{sent.Id}/lose", new { reason = "fiyat" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/quotes/{other.Id}/withdraw", null)).StatusCode);

        var open = await client.GetStringAsync("/api/quotes") ?? "";
        Assert.Contains("Taslak", open);
        Assert.DoesNotContain("Giden", open);
        Assert.DoesNotContain("Vazgec", open);
    }

    [Fact]
    public async Task TwoDrafts_GetDifferentNumbers_AndListIsNewestFirst()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var first = await CreateQuoteAsync(client, customerId, "Ilk", "1000");
        factory.Clock.Now = factory.Clock.Now.AddMinutes(1);
        var second = await CreateQuoteAsync(client, customerId, "Ikinci", "2000");

        Assert.NotEqual(first.Number, second.Number);
        Assert.Equal("TKF-2026-001", first.Number);
        Assert.Equal("TKF-2026-002", second.Number);

        var list = JsonDocument.Parse(await client.GetStringAsync("/api/quotes") ?? "[]").RootElement;
        Assert.Equal(second.Number, list[0].GetProperty("number").GetString());
        Assert.Equal(first.Number, list[1].GetProperty("number").GetString());
        Assert.Equal("Ikinci", list[0].GetProperty("title").GetString());
        Assert.Equal("Ada Ltd", list[0].GetProperty("customerName").GetString());
        Assert.Equal("2000", list[0].GetProperty("amount").GetString());
        Assert.Equal("TASLAK", list[0].GetProperty("status").GetString());
        Assert.Equal("Ayşe", list[0].GetProperty("ownerName").GetString());
        Assert.Equal(0, list[0].GetProperty("ageDays").GetInt32());
    }

    [Fact]
    public async Task Sales_CreatesAndSends_FinanceAndViewer_CannotWrite()
    {
        await using var factory = new QuoteApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Sales, "satis@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Finance, "finans@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Viewer, "izleyici@demo.test");
        using var sales = await LoginAsync(factory, "satis@demo.test");
        using var finance = await LoginAsync(factory, "finans@demo.test");
        using var viewer = await LoginAsync(factory, "izleyici@demo.test");
        var customerId = await CreateCustomerAsync(owner, "Ada Ltd");

        var created = await sales.PostAsJsonAsync("/api/quotes", Draft(customerId, "Satis", "1000"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var quote = ReadQuote(await created.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await sales.PostAsync($"/api/quotes/{quote.Id}/send", null)).StatusCode);

        var title = StoredTitle(factory, quote.Id);
        foreach (var client in new[] { finance, viewer })
        {
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsJsonAsync("/api/quotes", Draft(customerId, "Yasak", "1000")),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PatchAsJsonAsync($"/api/quotes/{quote.Id}", Draft(customerId, "Bozuk", "9")),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsync($"/api/quotes/{quote.Id}/send", null),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsJsonAsync($"/api/quotes/{quote.Id}/revisions", new { amount = "9", scopeNote = "" }),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsJsonAsync($"/api/quotes/{quote.Id}/lose", new { reason = "fiyat" }),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsync($"/api/quotes/{quote.Id}/withdraw", null),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/quotes")).StatusCode);
            Assert.Contains("Satis", await client.GetStringAsync("/api/quotes") ?? "");
        }

        Assert.Equal(title, StoredTitle(factory, quote.Id));
        Assert.Equal("GÖNDERİLDİ", StoredStatus(factory, quote.Id));
    }

    [Fact]
    public async Task OtherOrganization_CannotSeeOrPatchQuote()
    {
        await using var factory = new QuoteApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        using var other = await RegisterAsync(factory, "veli@diger.test");
        var customerId = await CreateCustomerAsync(owner, "Ada Ltd");
        var quote = await CreateQuoteAsync(owner, customerId, "Gizli baslik", "4321");
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/quotes/{quote.Id}/send", null)).StatusCode);

        var otherList = await other.GetStringAsync("/api/quotes") ?? "";
        Assert.DoesNotContain("Gizli baslik", otherList);
        Assert.DoesNotContain("4321", otherList);
        await IdentityHttp.AssertProblemAsync(
            await other.GetAsync($"/api/quotes/{quote.Id}/revisions"),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        await IdentityHttp.AssertProblemAsync(
            await other.PatchAsJsonAsync($"/api/quotes/{quote.Id}", Draft(customerId, "Bozuk", "9")),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        Assert.Equal("Gizli baslik", StoredTitle(factory, quote.Id));
        Assert.Equal("4321", StoredAmount(factory, quote.Id));
    }

    [Fact]
    public async Task Anonymous_ListAndCreate_AreUnauthorized()
    {
        await using var factory = new QuoteApiFactory();
        using var client = factory.CreateCookieClient();

        await IdentityHttp.AssertProblemAsync(await client.GetAsync("/api/quotes"), HttpStatusCode.Unauthorized, "AUTH_FAILED");
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync("/api/quotes", Draft(Guid.NewGuid(), "Cephe", "1000")),
            HttpStatusCode.Unauthorized,
            "AUTH_FAILED");
    }

    private static object Draft(Guid? customerId, string title, string amount, string validUntil = Today, string scopeNote = "") =>
        new { customerId, title, amount, validUntil, scopeNote };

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

    private static async Task<Guid> CreateCustomerAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/customers", new { name, contact = "", tags = "" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<QuoteRow> CreateQuoteAsync(HttpClient client, Guid customerId, string title, string amount)
    {
        var response = await client.PostAsJsonAsync("/api/quotes", Draft(customerId, title, amount));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ReadQuote(await response.Content.ReadAsStringAsync());
    }

    private static async Task AssertRejectedAsync(HttpClient client, object body, string code) =>
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync("/api/quotes", body),
            HttpStatusCode.UnprocessableEntity,
            code);

    private static QuoteRow ReadQuote(string body)
    {
        var root = JsonDocument.Parse(body).RootElement;
        return new QuoteRow(root.GetProperty("id").GetGuid(), root.GetProperty("number").GetString() ?? "");
    }

    private static string StatusOf(HttpResponseMessage response) =>
        JsonDocument.Parse(response.Content.ReadAsStringAsync().GetAwaiter().GetResult()).RootElement.GetProperty("status").GetString() ?? "";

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

    private static int Count(QuoteApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TenantFilterEnabled = false;
        return db.Quotes.Count();
    }

    private static string StoredTitle(QuoteApiFactory factory, Guid id) => Read(factory, db => db.Quotes.Single(quote => quote.Id == id).Title);

    private static string StoredStatus(QuoteApiFactory factory, Guid id) => Read(factory, db => db.Quotes.Single(quote => quote.Id == id).Status);

    private static string StoredAmount(QuoteApiFactory factory, Guid id) =>
        Read(factory, db => decimal.Truncate(db.Quotes.Single(quote => quote.Id == id).DraftAmount).ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static int RevisionCount(QuoteApiFactory factory, Guid id) =>
        Read(factory, db => db.QuoteRevisions.Count(revision => revision.QuoteId == id));

    private static string RevisionAmount(QuoteApiFactory factory, Guid id, int version) =>
        Read(factory, db => decimal.Truncate(db.QuoteRevisions.Single(revision => revision.QuoteId == id && revision.Version == version).Amount)
            .ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static T Read<T>(QuoteApiFactory factory, Func<AppDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TenantFilterEnabled = false;
        return read(db);
    }

    private sealed record QuoteRow(Guid Id, string Number);
}

internal sealed class MutableClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed class QuoteApiFactory : WebApplicationFactory<Program>
{
    public string DatabaseName { get; } = Guid.NewGuid().ToString();
    public MutableClock Clock { get; } = new(new DateTimeOffset(2026, 12, 19, 10, 0, 0, TimeSpan.Zero));

    public HttpClient CreateCookieClient() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
            AllowAutoRedirect = false
        });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(DatabaseName));
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}
