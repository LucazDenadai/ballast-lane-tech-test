using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using TaskBoard.Application.Users;
using TaskBoard.Application.Users.Sessions;
using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Tests.Users.Sessions;

public class LogoutHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeRefreshTokenRepository _refreshTokens = new();
    private readonly User _john = User.Create("john@example.com", "John", "hash", Now);
    private readonly SessionIssuer _issuer = new(Substitute.For<ITokenService>(), new FakeTimeProvider(Now));
    private readonly LogoutHandler _handler;

    public LogoutHandlerTests() => _handler = new LogoutHandler(_refreshTokens, new FakeTimeProvider(Now));

    [Fact]
    public async Task HandleAsync_RevokesThePresentedTokenOnly()
    {
        var (tokens, stored) = _issuer.Issue(_john);
        var (_, other) = _issuer.Issue(_john);
        await _refreshTokens.AddAsync(stored, CancellationToken.None);
        await _refreshTokens.AddAsync(other, CancellationToken.None);

        await _handler.HandleAsync(tokens.RefreshToken, CancellationToken.None);

        _refreshTokens.Revoked[stored.Id].ShouldBe((Now, (Guid?)null));
        _refreshTokens.Revoked.ShouldNotContainKey(other.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown")]
    public async Task HandleAsync_WithoutAKnownToken_DoesNothing(string? refreshToken)
    {
        await _handler.HandleAsync(refreshToken, CancellationToken.None);

        _refreshTokens.Revoked.ShouldBeEmpty();
    }
}
