using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using TaskBoard.Application.Users;
using TaskBoard.Application.Users.Sessions;
using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Tests.Users.Sessions;

public class SessionIssuerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly ITokenService _tokenService = Substitute.For<ITokenService>();
    private readonly AccessToken _accessToken = new("jwt", Now.AddMinutes(15));
    private readonly User _john = User.Create("john@example.com", "John", "hash", Now);
    private readonly SessionIssuer _issuer;

    public SessionIssuerTests()
    {
        _tokenService.CreateAccessToken(_john).Returns(_accessToken);
        _issuer = new SessionIssuer(_tokenService, new FakeTimeProvider(Now));
    }

    [Fact]
    public void Issue_ReturnsTheAccessTokenAndARefreshTokenStoredOnlyByItsHash()
    {
        var (tokens, stored) = _issuer.Issue(_john);

        tokens.AccessToken.ShouldBe(_accessToken);
        tokens.RefreshToken.Length.ShouldBe(43); // 32 random bytes in Base64URL, no padding
        tokens.RefreshTokenExpiresAt.ShouldBe(Now.AddDays(7));
        stored.UserId.ShouldBe(_john.Id);
        stored.TokenHash.ShouldBe(SessionIssuer.Hash(tokens.RefreshToken));
        stored.ExpiresAt.ShouldBe(tokens.RefreshTokenExpiresAt);
    }

    [Fact]
    public void Issue_GivesADifferentRefreshTokenEveryTime() =>
        _issuer.Issue(_john).Tokens.RefreshToken.ShouldNotBe(_issuer.Issue(_john).Tokens.RefreshToken);

    [Fact]
    public void Hash_IsLowerCaseSha256Hex() =>
        SessionIssuer.Hash("abc").ShouldBe("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
}
