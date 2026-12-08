using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using TaskBoard.Api.Shared.Authentication;

namespace TaskBoard.Api.Shared;

/// <summary>
/// Setup shared by the Users API and the Tasks API (ADR-0002), so both hosts behave the same way.
/// Each host's Program.cs adds only what is specific to that API.
/// </summary>
public static class ApiDefaults
{
    private const string HealthPath = "/health";
    private const string CorsOriginsKey = "Cors:AllowedOrigins";

    public static WebApplicationBuilder AddApiDefaults(this WebApplicationBuilder builder, bool allowCredentials = false)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddControllers();
        builder.Services.AddProblemDetails();
        builder.Services.AddJwtAuthentication();
        builder.Services.AddHealthChecks();
        builder.Services.AddOpenApi();

        // The SPA runs on another origin (ADR-0002). Only the configured origins are allowed; none if unset.
        // Credentials (Users API only) let the refresh cookie reach /auth (ADR-0004); safe because the origins are explicit.
        var allowedOrigins = builder.Configuration.GetSection(CorsOriginsKey).Get<string[]>() ?? [];
        builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy =>
        {
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
            if (allowCredentials)
            {
                policy.AllowCredentials();
            }
        }));

        return builder;
    }

    public static WebApplication MapApiDefaults(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // OWASP REST hardening headers (#46, ZAP baseline). Set when the response starts, so error
        // responses written by the exception handler or the authentication middleware get them too.
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                // same-origin: CORP never applies to CORS fetches, so the SPA on another origin is unaffected.
                headers["Cross-Origin-Resource-Policy"] = "same-origin";
                // Responses carry one user's data: never cache them.
                headers.CacheControl = "no-store";
                return Task.CompletedTask;
            });
            await next(context);
        });

        // In every environment: clients get a generic 500 ProblemDetails, the exception goes to the log only (ADR-0002).
        app.UseExceptionHandler();
        app.UseCors();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        // Public on purpose (ADR-0004): used by Docker Compose health checks and monitoring.
        app.MapHealthChecks(HealthPath);

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }
}
