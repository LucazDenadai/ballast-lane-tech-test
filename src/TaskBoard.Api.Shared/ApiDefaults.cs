using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace TaskBoard.Api.Shared;

/// <summary>
/// Setup shared by the Users API and the Tasks API (ADR-0002), so both hosts behave the same way.
/// </summary>
public static class ApiDefaults
{
    public const string HealthPath = "/health";

    public static WebApplicationBuilder AddApiDefaults(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddControllers();
        builder.Services.AddHealthChecks();

        return builder;
    }

    public static WebApplication MapApiDefaults(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Public on purpose (ADR-0004): used by Docker Compose health checks and monitoring.
        app.MapHealthChecks(HealthPath);
        app.MapControllers();

        return app;
    }
}
