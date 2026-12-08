using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskBoard.Tasks.Api.Tests.OpenApi;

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
    public async Task OpenApiAndSwaggerUi_WhenNotEnabled_AreNotFound(string path)
    {
        using var client = CreateClient(enabled: false);

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    // The setting is given here, not taken from appsettings.Development.json, so each test owns its input.
    private HttpClient CreateClient(bool enabled) =>
        factory.WithWebHostBuilder(host => host.UseSetting("OpenApi:Enabled", enabled ? "true" : "false")).CreateClient();
}
