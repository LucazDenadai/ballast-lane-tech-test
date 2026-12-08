using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using TaskBoard.Application.Common;
using TaskBoard.Application.Users;
using TaskBoard.Application.Users.Sessions;
using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Tests.Users.Sessions;

public class RefreshSessionHandlerTests
{
    private static readonly DateTimeOffset LoggedInAt = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeUserRepository _users = new();
    private readonly FakeRefreshTokenRepository _refreshTokens = new();
    private readonly ITokenService _tokenService = Substitute.For<ITokenService>();
    private readonly FakeTimeProvider _clock = new(LoggedInAt);
    private readonly User _john = User.Create("john@example.com", "John", "hash", LoggedInAt);
    private readonly RefreshSessionHandler _handler;
    private readonly SessionIssuer _issuer;

    public RefreshSessionHandlerTests()
    {
        _users.Users.Add(_john);
        _tokenService.CreateAccessToken(_john).Returns(new AccessToken("jwt", LoggedInAt.AddMinutes(15)));
        _issuer = new SessionIssuer(_tokenService, _clock);
        _handler = new RefreshSessionHandler(_refreshTokens, _users, _issuer, _clock);
    }

    [Fact]
    public async Task HandleAsync_WithAnActiveToken_RotatesIt()
    {
        var (login, old) = await LogInAsync();
        _clock.Advance(TimeSpan.FromHours(1));

        var result = await _handler.HandleAsync(login.RefreshToken, CancellationToken.None);

        result.Value!.AccessToken.Token.ShouldBe("jwt");
        result.Value.RefreshToken.ShouldNotBe(login.RefreshToken);
        var replacement = _refreshTokens.Tokens.Single(token => token.TokenHash == SessionIssuer.Hash(result.Value.RefreshToken));
        _refreshTokens.Revoked[old.Id].ShouldBe((_clock.GetUtcNow(), (Guid?)replacement.Id));
        _refreshTokens.Revoked.ShouldNotContainKey(replacement.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-token-we-issued")]
    public async Task HandleAsync_WithAMissingOrUnknownToken_IsUnauthorized(string? refreshToken)
    {
        await LogInAsync();

        var result = await _handler.HandleAsync(refreshToken, CancellationToken.None);

        result.Error.ShouldBe(new UnauthorizedError(RefreshSessionHandler.SessionEndedError));
        _refreshTokens.Tokens.Count.ShouldBe(1);
    }

    [Fact]
    public async Task HandleAsync_WithAnExpiredToken_IsUnauthorizedAndIssuesNothing()
    {
        var (login, _) = await LogInAsync();
        _clock.Advance(SessionIssuer.RefreshTokenLifetime);

        var result = await _handler.HandleAsync(login.RefreshToken, CancellationToken.None);

        result.Error.ShouldBe(new UnauthorizedError(RefreshSessionHandler.SessionEndedError));
        _refreshTokens.Tokens.Count.ShouldBe(1);
    }

    [Fact]
    public async Task HandleAsync_WithAnAlreadyRotatedToken_RevokesEveryTokenOfTheUser()
    {
        var (login, _) = await LogInAsync();
        var (otherDevice, _) = await LogInAsync();
        var rotated = await _handler.HandleAsync(login.RefreshToken, CancellationToken.None);

        var tokensBefore = _refreshTokens.Tokens.Count;

        var result = await _handler.HandleAsync(login.RefreshToken, CancellationToken.None);

        result.Error.ShouldBe(new UnauthorizedError(RefreshSessionHandler.SessionEndedError));
        _refreshTokens.Tokens.Count.ShouldBe(tokensBefore);
        (await _handler.HandleAsync(rotated.Value!.RefreshToken, CancellationToken.None)).IsSuccess.ShouldBeFalse();
        (await _handler.HandleAsync(otherDevice.RefreshToken, CancellationToken.None)).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public async Task HandleAsync_WhenTheUserNoLongerExists_IsUnauthorized()
    {
        var (login, _) = await LogInAsync();
        _users.Users.Clear();

        var result = await _handler.HandleAsync(login.RefreshToken, CancellationToken.None);

        result.Error.ShouldBe(new UnauthorizedError(RefreshSessionHandler.SessionEndedError));
    }

    [Fact]
    public async Task HandleAsync_AfterLogout_IsUnauthorizedAndRevokesEveryTokenOfTheUser()
    {
        var (login, _) = await LogInAsync();
        var (otherDevice, other) = await LogInAsync();
        await new LogoutHandler(_refreshTokens, _clock).HandleAsync(login.RefreshToken, CancellationToken.None);

        var result = await _handler.HandleAsync(login.RefreshToken, CancellationToken.None);

        // A logged-out token coming back is treated like any reused token (ADR-0004).
        result.Error.ShouldBe(new UnauthorizedError(RefreshSessionHandler.SessionEndedError));
        _refreshTokens.Revoked.ShouldContainKey(other.Id);
        (await _handler.HandleAsync(otherDevice.RefreshToken, CancellationToken.None)).IsSuccess.ShouldBeFalse();
    }

    private async Task<(SessionTokens Tokens, RefreshToken Stored)> LogInAsync()
    {
        var issued = _issuer.Issue(_john);
        await _refreshTokens.AddAsync(issued.Stored, CancellationToken.None);
        return issued;
    }
}
