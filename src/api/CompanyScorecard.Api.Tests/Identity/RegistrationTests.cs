using System.Net;
using CompanyScorecard.Api.Tests.Api;

namespace CompanyScorecard.Api.Tests.Identity;

public class RegistrationTests
{
    [Fact]
    public async Task FirstRegistration_OwnsDemoOrganizasyon()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();

        var response = await IdentityHttp.RegisterAsync(client, "Ayşe", "ayse@demo.test", "parola123");
        var body = await IdentityHttp.BodyAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Demo Organizasyon", body);
        Assert.Contains("Owner", body);

        var me = await client.GetAsync("/api/me");
        var meBody = await IdentityHttp.BodyAsync(me);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Contains("Demo Organizasyon", meBody);
        Assert.Contains("Owner", meBody);
    }

    [Fact]
    public async Task EmptyName_IsRejected_AndDoesNotOpenSession()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();

        var response = await IdentityHttp.RegisterAsync(client, "  ", "ayse@demo.test", "parola123");

        await IdentityHttp.AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "NAME_REQUIRED");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Theory]
    [InlineData("kisa")]
    [InlineData("1234567")]
    public async Task ShortPassword_IsRejected(string password)
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();

        var response = await IdentityHttp.RegisterAsync(client, "Ayşe", "ayse@demo.test", password);

        await IdentityHttp.AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "PASSWORD_LENGTH");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task PasswordLongerThan72_IsRejected()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();

        var response = await IdentityHttp.RegisterAsync(client, "Ayşe", "ayse@demo.test", new string('a', 73));

        await IdentityHttp.AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "PASSWORD_LENGTH");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task PasswordOf72_IsAccepted()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();

        var response = await IdentityHttp.RegisterAsync(client, "Ayşe", "ayse@demo.test", new string('a', 72));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("ayse.demo.test")]
    [InlineData("ayse@")]
    [InlineData("@demo.test")]
    public async Task EmailWithoutAtBetweenCharacters_IsRejected(string email)
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();

        var response = await IdentityHttp.RegisterAsync(client, "Ayşe", email, "parola123");

        await IdentityHttp.AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "EMAIL_FORMAT");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task DuplicateEmail_IsRejected()
    {
        await using var factory = new ScorecardApiFactory();
        using var first = factory.CreateCookieClient();
        using var second = factory.CreateCookieClient();

        Assert.Equal(HttpStatusCode.OK, (await IdentityHttp.RegisterAsync(first, "Ayşe", "ayse@demo.test", "parola123")).StatusCode);

        var response = await IdentityHttp.RegisterAsync(second, "Ali", "ayse@demo.test", "parola123");

        await IdentityHttp.AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "EMAIL_TAKEN");
        Assert.DoesNotContain("ayse@demo.test", await IdentityHttp.BodyAsync(response));
        Assert.Equal(HttpStatusCode.Unauthorized, (await second.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task EmailComparison_IgnoresCaseAndSurroundingSpace()
    {
        await using var factory = new ScorecardApiFactory();
        using var first = factory.CreateCookieClient();
        using var second = factory.CreateCookieClient();

        Assert.Equal(
            HttpStatusCode.OK,
            (await IdentityHttp.RegisterAsync(first, "Ayşe", "  User@x.com  ", "parola123")).StatusCode);

        var response = await IdentityHttp.RegisterAsync(second, "Ali", "user@x.com", "parola123");

        await IdentityHttp.AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "EMAIL_TAKEN");
    }
}
