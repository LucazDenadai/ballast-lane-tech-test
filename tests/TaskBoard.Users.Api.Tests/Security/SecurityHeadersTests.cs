using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskBoard.Users.Api.Tests.Security;

/// <summary>OWASP REST hardening headers on every response, errors included (#46, ZAP baseline).</summary>
public class SecurityHeadersTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("/health")]
    [InlineData("/users/me")]
    public async Task Response_HasSecurityHeaders(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        response.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
        response.Headers.GetValues("Cross-Origin-Resource-Policy").ShouldBe(["same-origin"]);
        response.Headers.CacheControl?.NoStore.ShouldBe(true);
    }
}
