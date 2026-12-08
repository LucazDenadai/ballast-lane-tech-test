using System.Security.Claims;

using Microsoft.IdentityModel.JsonWebTokens;

namespace TaskBoard.Api.Shared.Authentication;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The caller's user id: only ever the token's <c>sub</c> claim (ADR-0004), never the request body.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        return Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;
    }
}
