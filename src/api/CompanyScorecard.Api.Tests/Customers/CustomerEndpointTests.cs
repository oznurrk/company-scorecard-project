using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Tests.Api;
using CompanyScorecard.Api.Tests.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyScorecard.Api.Tests.Customers;

public class CustomerEndpointTests
{
    [Fact]
    public async Task Owner_CreatesCard_AndListShowsTrimmedName()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");

        var created = await client.PostAsJsonAsync("/api/customers", new { name = "  Ada Ltd  ", contact = "", tags = "" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var card = await ReadCardAsync(created);
        Assert.Equal("Ada Ltd", card.Name);
        var names = await ListNamesAsync(client);
        Assert.Equal(new[] { "Ada Ltd" }, names);
    }

    [Fact]
    public async Task EmptyWhitespaceAndTooLongName_RejectWithoutRow()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var before = Count(factory);

        await AssertRejectedAsync(client, new { name = "", contact = "", tags = "" }, "NAME_REQUIRED");
        await AssertRejectedAsync(client, new { name = "   ", contact = "", tags = "" }, "NAME_REQUIRED");
        await AssertRejectedAsync(client, new { name = new string('a', 201), contact = "", tags = "" }, "NAME_REQUIRED");

        Assert.Equal(before, Count(factory));
    }

    [Fact]
    public async Task Sales_CreatesAndPatches_FinanceAndViewer_ReadOnly()
    {
        await using var factory = new ScorecardApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Sales, "satis@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Finance, "finans@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Viewer, "izleyici@demo.test");
        using var sales = await LoginAsync(factory, "satis@demo.test");
        using var finance = await LoginAsync(factory, "finans@demo.test");
        using var viewer = await LoginAsync(factory, "izleyici@demo.test");

        var created = await sales.PostAsJsonAsync("/api/customers", new { name = "Ada Ltd", contact = "eski", tags = "eski" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var card = await ReadCardAsync(created);

        var patched = await sales.PatchAsJsonAsync($"/api/customers/{card.Id}", new { name = "Yeni Ada", contact = "yeni", tags = "vip" });
        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);
        var names = await ListNamesAsync(sales);
        Assert.Contains("Yeni Ada", names);
        var listed = JsonDocument.Parse(await sales.GetStringAsync("/api/customers") ?? "[]");
        var row = listed.RootElement.EnumerateArray().Single(item => item.GetProperty("name").GetString() == "Yeni Ada");
        Assert.Equal("yeni", row.GetProperty("contact").GetString());
        Assert.Equal("vip", row.GetProperty("tags")[0].GetString());

        var count = Count(factory);
        await IdentityHttp.AssertProblemAsync(
            await finance.PostAsJsonAsync("/api/customers", new { name = "Yasak", contact = "", tags = "" }),
            HttpStatusCode.Forbidden,
            "FORBIDDEN");
        await IdentityHttp.AssertProblemAsync(
            await finance.PatchAsJsonAsync($"/api/customers/{card.Id}", new { name = "Bozuk", contact = "", tags = "" }),
            HttpStatusCode.Forbidden,
            "FORBIDDEN");
        await IdentityHttp.AssertProblemAsync(
            await viewer.PostAsJsonAsync("/api/customers", new { name = "Yasak", contact = "", tags = "" }),
            HttpStatusCode.Forbidden,
            "FORBIDDEN");
        await IdentityHttp.AssertProblemAsync(
            await viewer.PatchAsJsonAsync($"/api/customers/{card.Id}", new { name = "Bozuk", contact = "", tags = "" }),
            HttpStatusCode.Forbidden,
            "FORBIDDEN");
        Assert.Equal(count, Count(factory));
        Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync("/api/customers")).StatusCode);
        Assert.Contains("Yeni Ada", await ListNamesAsync(finance));
        Assert.Contains("Yeni Ada", await ListNamesAsync(viewer));
        Assert.DoesNotContain("Bozuk", await ListNamesAsync(owner));
    }

    [Fact]
    public async Task OtherOrganization_CannotSeeOrPatch_AndBodyOrgIdIsIgnored()
    {
        await using var factory = new ScorecardApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        using var other = await RegisterAsync(factory, "veli@diger.test");
        var otherOrgId = OrganizationIdOf(factory, "veli@diger.test");

        var created = await owner.PostAsJsonAsync(
            "/api/customers",
            new { name = "Kuzey Cam", contact = "555", tags = "fabrika", organizationId = otherOrgId });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var card = await ReadCardAsync(created);
        Assert.Equal(OrganizationIdOf(factory, "ayse@demo.test"), StoredOrganizationId(factory, card.Id));

        var otherList = await other.GetStringAsync("/api/customers") ?? "";
        Assert.DoesNotContain("Kuzey Cam", otherList);
        Assert.DoesNotContain("555", otherList);
        Assert.DoesNotContain("fabrika", otherList);

        await IdentityHttp.AssertProblemAsync(
            await other.PatchAsJsonAsync($"/api/customers/{card.Id}", new { name = "Bozuk", contact = "000", tags = "yabanci" }),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        Assert.Equal(new[] { "Kuzey Cam" }, await ListNamesAsync(owner));
        Assert.Equal("555", ContactOf(factory, card.Id));
    }

    [Fact]
    public async Task Anonymous_ListAndCreate_AreUnauthorized()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();

        await IdentityHttp.AssertProblemAsync(await client.GetAsync("/api/customers"), HttpStatusCode.Unauthorized, "AUTH_FAILED");
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync("/api/customers", new { name = "Ada Ltd", contact = "", tags = "" }),
            HttpStatusCode.Unauthorized,
            "AUTH_FAILED");
    }

    [Fact]
    public async Task Owner_PatchesName_AndListShowsNewName()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var created = await ReadCardAsync(await client.PostAsJsonAsync("/api/customers", new { name = "Eski", contact = "", tags = "" }));

        var patched = await client.PatchAsJsonAsync($"/api/customers/{created.Id}", new { name = "Yeni Unvan", contact = "", tags = "" });

        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);
        Assert.Equal(new[] { "Yeni Unvan" }, await ListNamesAsync(client));
    }

    [Fact]
    public async Task ContactTagsDuplicatesAndTurkishOrder()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var before = Count(factory);

        var blankContact = await ReadCardAsync(await client.PostAsJsonAsync(
            "/api/customers",
            new { name = "Bos Iletisim", contact = "   ", tags = "alpha, , beta" }));
        Assert.Equal("", blankContact.Contact);
        Assert.Equal(new[] { "alpha", "beta" }, blankContact.Tags);

        var once = await ReadCardAsync(await client.PostAsJsonAsync(
            "/api/customers",
            new { name = "Tek Etiket", contact = "", tags = "vip, vip" }));
        Assert.Equal(new[] { "vip" }, once.Tags);

        await AssertRejectedAsync(client, new { name = "X", contact = new string('c', 201), tags = "" }, "CONTACT_LENGTH");
        await AssertRejectedAsync(client, new { name = "X", contact = "", tags = string.Join(',', Enumerable.Range(1, 9).Select(n => $"t{n}")) }, "TAG_INVALID");
        await AssertRejectedAsync(client, new { name = "X", contact = "", tags = new string('e', 41) }, "TAG_INVALID");
        Assert.Equal(before + 2, Count(factory));

        await client.PostAsJsonAsync("/api/customers", new { name = "Ada Ltd", contact = "", tags = "" });
        await client.PostAsJsonAsync("/api/customers", new { name = "Ada Ltd", contact = "", tags = "" });
        foreach (var name in new[] { "İpek", "Cem", "Çetin", "Iris" })
        {
            Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/customers", new { name, contact = "", tags = "" })).StatusCode);
        }

        var names = await ListNamesAsync(client);
        Assert.Equal(2, names.Count(name => name == "Ada Ltd"));
        Assert.True(Array.IndexOf(names, "Cem") < Array.IndexOf(names, "Çetin"));
        Assert.True(Array.IndexOf(names, "Iris") < Array.IndexOf(names, "İpek"));
    }

    private static async Task<HttpClient> RegisterAsync(ScorecardApiFactory factory, string email)
    {
        var client = factory.CreateCookieClient();
        var response = await IdentityHttp.RegisterAsync(client, "Ayşe", email, "parola123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private static async Task<HttpClient> LoginAsync(ScorecardApiFactory factory, string email)
    {
        var client = factory.CreateCookieClient();
        var response = await IdentityHttp.LoginAsync(client, email, "parola123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private static async Task AddMemberAsync(ScorecardApiFactory factory, string ownerEmail, MemberRole role, string email)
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

    private static int Count(ScorecardApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TenantFilterEnabled = false;
        return db.Customers.Count();
    }

    private static Guid OrganizationIdOf(ScorecardApiFactory factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TenantFilterEnabled = false;
        var user = db.Users.Single(candidate => candidate.NormalizedEmail == email);
        return db.Memberships.Single(membership => membership.UserId == user.Id).OrganizationId;
    }

    private static Guid StoredOrganizationId(ScorecardApiFactory factory, Guid id)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TenantFilterEnabled = false;
        return db.Customers.Single(customer => customer.Id == id).OrganizationId;
    }

    private static string ContactOf(ScorecardApiFactory factory, Guid id)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TenantFilterEnabled = false;
        return db.Customers.Single(customer => customer.Id == id).Contact;
    }

    private static async Task AssertRejectedAsync(HttpClient client, object body, string code)
    {
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync("/api/customers", body),
            HttpStatusCode.UnprocessableEntity,
            code);
    }

    private static async Task<string[]> ListNamesAsync(HttpClient client)
    {
        var body = await client.GetStringAsync("/api/customers") ?? "[]";
        return JsonDocument.Parse(body).RootElement.EnumerateArray()
            .Select(item => item.GetProperty("name").GetString() ?? "")
            .ToArray();
    }

    private static async Task<Card> ReadCardAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        var root = JsonDocument.Parse(body).RootElement;
        if (root.ValueKind == JsonValueKind.Array)
        {
            root = root.EnumerateArray().First();
        }

        var tags = root.GetProperty("tags").EnumerateArray().Select(tag => tag.GetString() ?? "").ToArray();
        return new Card(
            root.GetProperty("id").GetGuid(),
            root.GetProperty("name").GetString() ?? "",
            root.GetProperty("contact").GetString() ?? "",
            tags);
    }

    private sealed record Card(Guid Id, string Name, string Contact, string[] Tags);
}
