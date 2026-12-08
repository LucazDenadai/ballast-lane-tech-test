using System.Text;

using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

using TaskBoard.Application.Common.Authentication;
using TaskBoard.Domain.Users;
using TaskBoard.Infrastructure.Security;

namespace TaskBoard.Infrastructure.Tests.Security;

public class JwtTokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private static readonly JwtOptions Options = new() { SigningKey = "test-signing-key-with-at-least-32-bytes!" };

    private readonly User _user = User.Create("john@example.com", "John", "hash", Now);
    private readonly JwtTokenService _service = new(Microsoft.Extensions.Options.Options.Create(Options), new FakeTimeProvider(Now));

    [Fact]
    public void CreateAccessToken_ExpiresAfterTheConfiguredLifetime() =>
        _service.CreateAccessToken(_user).ExpiresAt.ShouldBe(Now.AddMinutes(15));

    [Fact]
    public async Task CreateAccessToken_IsSignedForTheIssuerAndAudienceWithTheUserClaims()
    {
        var token = _service.CreateAccessToken(_user);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = Options.Issuer,
            ValidAudience = Options.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Options.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            LifetimeValidator = (notBefore, expires, _, _) => notBefore == Now.UtcDateTime && expires == Now.AddMinutes(15).UtcDateTime,
        });

        result.IsValid.ShouldBeTrue(result.Exception?.Message);
        result.Claims["sub"].ShouldBe(_user.Id.ToString());
        result.Claims["email"].ShouldBe("john@example.com");
        result.Claims["name"].ShouldBe("John");
        result.Claims["jti"].ShouldBeOfType<string>().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void CreateAccessToken_GivesEachTokenADifferentId()
    {
        var handler = new JsonWebTokenHandler();

        var first = handler.ReadJsonWebToken(_service.CreateAccessToken(_user).Token).Id;
        var second = handler.ReadJsonWebToken(_service.CreateAccessToken(_user).Token).Id;

        first.ShouldNotBe(second);
    }

    [Fact]
    public void Constructor_WithASigningKeyShorterThan256Bits_Throws() =>
        Should.Throw<OptionsValidationException>(() => new JwtTokenService(
            Microsoft.Extensions.Options.Options.Create(new JwtOptions { SigningKey = "too-short" }), TimeProvider.System));
}
