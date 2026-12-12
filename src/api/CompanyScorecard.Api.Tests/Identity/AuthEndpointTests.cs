using System.Net;
using CompanyScorecard.Api.Tests.Api;

namespace CompanyScorecard.Api.Tests.Identity;

public class AuthEndpointTests
{
    [Fact]
    public async Task Login_WithOriginalEmailSpelling_OpensSession()
    {
        await using var factory = new ScorecardApiFactory();
        using var registered = factory.CreateCookieClient();
        using var client = factory.CreateCookieClient();

        Assert.Equal(
            HttpStatusCode.OK,
            (await IdentityHttp.RegisterAsync(registered, "Ayşe", "User@x.com", "parola123")).StatusCode);

        var response = await IdentityHttp.LoginAsync(client, "User@x.com", "parola123");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task WrongPassword_AndUnknownEmail_ReturnTheSameBodyWithoutEmail()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();
        Assert.Equal(
            HttpStatusCode.OK,
            (await IdentityHttp.RegisterAsync(client, "Ayşe", "ayse@demo.test", "parola123")).StatusCode);

        using var wrongClient = factory.CreateCookieClient();
        using var unknownClient = factory.CreateCookieClient();
        var wrong = await IdentityHttp.LoginAsync(wrongClient, "ayse@demo.test", "yanlisparola");
        var unknown = await IdentityHttp.LoginAsync(unknownClient, "yok@demo.test", "parola123");

        await IdentityHttp.AssertProblemAsync(wrong, HttpStatusCode.Unauthorized, "AUTH_FAILED");
        await IdentityHttp.AssertProblemAsync(unknown, HttpStatusCode.Unauthorized, "AUTH_FAILED");
        var wrongBody = await IdentityHttp.BodyAsync(wrong);
        var unknownBody = await IdentityHttp.BodyAsync(unknown);
        Assert.Equal(wrongBody, unknownBody);
        Assert.DoesNotContain("ayse@demo.test", wrongBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("yok@demo.test", unknownBody, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Unauthorized, (await wrongClient.GetAsync("/api/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await unknownClient.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task Logout_ThenMe_IsUnauthorized()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();
        Assert.Equal(
            HttpStatusCode.OK,
            (await IdentityHttp.RegisterAsync(client, "Ayşe", "ayse@demo.test", "parola123")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/me")).StatusCode);

        var logout = await client.PostAsync("/api/auth/logout", content: null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task Me_WithoutLogin_IsUnauthorized()
    {
        await using var factory = new ScorecardApiFactory();
        using var client = factory.CreateCookieClient();

        var response = await client.GetAsync("/api/me");

        await IdentityHttp.AssertProblemAsync(response, HttpStatusCode.Unauthorized, "AUTH_FAILED");
    }

    [Fact]
    public async Task SecondOrganization_CannotReadDemoNameOrMembers()
    {
        await using var factory = new ScorecardApiFactory();
        using var demo = factory.CreateCookieClient();
        using var other = factory.CreateCookieClient();

        Assert.Equal(
            HttpStatusCode.OK,
            (await IdentityHttp.RegisterAsync(demo, "Ayşe", "gizli@demo.test", "parola123")).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await IdentityHttp.RegisterAsync(other, "Ali", "ali@baska.test", "parola123")).StatusCode);

        var demoBody = await IdentityHttp.BodyAsync(await demo.GetAsync("/api/me"));
        var otherBody = await IdentityHttp.BodyAsync(await other.GetAsync("/api/me"));

        Assert.Contains("Demo Organizasyon", demoBody);
        Assert.Contains("gizli@demo.test", demoBody);
        Assert.DoesNotContain("Demo Organizasyon", otherBody);
        Assert.DoesNotContain("gizli@demo.test", otherBody);
        Assert.Contains("Yeni kurum", otherBody);
        Assert.Contains("ali@baska.test", otherBody);
    }
}
