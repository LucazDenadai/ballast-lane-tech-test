using System.Net;
using System.Text.Json;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskBoard.Users.Api.Tests.OpenApi;

/// <summary>The OpenAPI document and Swagger UI exist only where <c>OpenApi:Enabled</c> is true (ADR-0007).</summary>
public class OpenApiDocumentTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GetOpenApiDocument_WhenEnabled_DeclaresTheBearerScheme()
    {
        using var client = CreateClient(enabled: true);

        using var response = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var document = await response.Content.ReadAsStringAsync();
        document.ShouldContain("\"openapi\"");
        document.ShouldContain("\"securitySchemes\"");
        document.ShouldContain("\"bearer\"");
    }

    [Theory]
    [InlineData("/users/me", "get", true)]
    [InlineData("/users", "post", false)]
    [InlineData("/auth/login", "post", false)]
    [InlineData("/auth/refresh", "post", false)]
    public async Task GetOpenApiDocument_RequiresTheBearerTokenOnlyOnAuthorizedEndpoints(string path, string verb, bool requiresToken)
    {
        using var client = CreateClient(enabled: true);

        using var document = JsonDocument.Parse(await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative)));

        var operation = document.RootElement.GetProperty("paths").GetProperty(path).GetProperty(verb);
        operation.TryGetProperty("security", out _).ShouldBe(requiresToken);
        document.RootElement.TryGetProperty("security", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task GetSwaggerUi_WhenEnabled_ServesThePage()
    {
        using var client = CreateClient(enabled: true);

        using var response = await client.GetAsync(new Uri("/swagger/index.html", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldContain("swagger-ui");
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/swagger/index.html")]
    public async Task OpenApiAndSwaggerUi_WhenDisabled_AreNotFound(string path)
    {
        using var client = CreateClient(enabled: false);

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/swagger/index.html")]
    public async Task OpenApiAndSwaggerUi_InProductionWithoutTheSetting_AreNotFound(string path)
    {
        // Production reads no appsettings.Development.json, so nothing turns it on: the default must be off.
        using var client = factory.WithWebHostBuilder(host => host
            .UseEnvironment("Production")
            .UseSetting("Jwt:SigningKey", "production-test-signing-key-at-least-256-bits-long")).CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    // The setting is given here, not taken from appsettings.Development.json, so each test owns its input.
    private HttpClient CreateClient(bool enabled) =>
        factory.WithWebHostBuilder(host => host.UseSetting("OpenApi:Enabled", enabled ? "true" : "false")).CreateClient();
}
