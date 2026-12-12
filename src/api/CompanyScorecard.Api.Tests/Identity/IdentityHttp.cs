using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CompanyScorecard.Api.Tests.Api;

namespace CompanyScorecard.Api.Tests.Identity;

internal static class IdentityHttp
{
    public static Task<HttpResponseMessage> RegisterAsync(
        HttpClient client,
        string? name,
        string? email,
        string? password) =>
        client.PostAsJsonAsync("/api/auth/register", new { name, email, password });

    public static Task<HttpResponseMessage> LoginAsync(HttpClient client, string? email, string? password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    public static async Task<string> BodyAsync(HttpResponseMessage response) =>
        await response.Content.ReadAsStringAsync();

    public static string Code(string body) =>
        JsonDocument.Parse(body).RootElement.GetProperty("code").GetString() ?? "";

    public static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await BodyAsync(response);
        Assert.Equal(code, Code(body));
    }
}
