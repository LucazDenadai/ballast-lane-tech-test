using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskBoard.Users.Api.Tests.Cors;

public class CorsPreflightTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string FrontendOrigin = "http://localhost:4200";

    [Fact]
    public async Task Preflight_FromFrontendOrigin_IsAllowed()
    {
        using var response = await SendPreflightAsync(FrontendOrigin);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.Headers.GetValues("Access-Control-Allow-Origin").ShouldBe([FrontendOrigin]);
        string.Join(',', response.Headers.GetValues("Access-Control-Allow-Headers")).ToUpperInvariant().ShouldContain("AUTHORIZATION");
        // The refresh cookie must reach /auth/refresh from the SPA (ADR-0004).
        response.Headers.GetValues("Access-Control-Allow-Credentials").ShouldBe(["true"]);
    }

    [Fact]
    public async Task Preflight_FromUnknownOrigin_IsNotAllowed()
    {
        using var response = await SendPreflightAsync("https://evil.example");

        response.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
    }

    private async Task<HttpResponseMessage> SendPreflightAsync(string origin)
    {
        // The origin is set here, not taken from appsettings.Development.json, so the test owns its input.
        using var client = factory
            .WithWebHostBuilder(host => host.UseSetting("Cors:AllowedOrigins:0", FrontendOrigin))
            .CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, new Uri("/health", UriKind.Relative));
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return await client.SendAsync(request);
    }
}
