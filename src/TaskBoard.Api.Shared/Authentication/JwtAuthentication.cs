using System.Text;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using TaskBoard.Application.Common.Authentication;

namespace TaskBoard.Api.Shared.Authentication;

/// <summary>
/// JWT bearer validation configured once for both APIs (ADR-0004): same issuer, audience and key, a small clock skew.
/// The Tasks API authenticates requests without calling the Users API or the database.
/// </summary>
internal static class JwtAuthentication
{
    private static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .Validate(
                options => Encoding.UTF8.GetByteCount(options.SigningKey) >= JwtOptions.MinSigningKeyBytes,
                $"Jwt:SigningKey must have at least {JwtOptions.MinSigningKeyBytes} bytes.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                // Keep the JWT claim names (sub, email, name) instead of mapping them to long URIs.
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Value.SigningKey)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = ClockSkew,
                };
                bearer.Events = new JwtBearerEvents { OnChallenge = WriteProblemDetailsAsync };
            });
        services.AddAuthorization();

        return services;
    }

    /// <summary>A 401 has the same ProblemDetails body as every other error, and never says why the token failed.</summary>
    private static async Task WriteProblemDetailsAsync(JwtBearerChallengeContext context)
    {
        context.HandleResponse();
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.Headers.WWWAuthenticate = JwtBearerDefaults.AuthenticationScheme;

        await context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context.HttpContext,
            ProblemDetails = { Status = StatusCodes.Status401Unauthorized, Detail = "A valid access token is required." },
        });
    }
}
