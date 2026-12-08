using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using TaskBoard.Application.Common;
using TaskBoard.Application.Users;
using TaskBoard.Application.Users.Login;
using TaskBoard.Application.Users.Sessions;
using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Tests.Users.Login;

public class LoginHandlerTests
{
    private const string Password = "Kanban#Board2026";
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeUserRepository _users = new();
    private readonly FakeRefreshTokenRepository _refreshTokens = new();
    private readonly IPasswordHasher _passwordHasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokenService = Substitute.For<ITokenService>();
    private readonly AccessToken _token = new("jwt", new DateTimeOffset(2026, 12, 8, 10, 15, 0, TimeSpan.Zero));
    private readonly User _john = User.Create("john@example.com", "John", "john-hash", DateTimeOffset.UnixEpoch);
    private readonly LoginHandler _handler;

    public LoginHandlerTests()
    {
        _users.Users.Add(_john);
        _passwordHasher.Verify("john-hash", Password).Returns(true);
        _tokenService.CreateAccessToken(_john).Returns(_token);
        _handler = new LoginHandler(
            _users, _passwordHasher, new SessionIssuer(_tokenService, new FakeTimeProvider(Now)), _refreshTokens);
    }

    [Theory]
    [InlineData("john@example.com")]
    [InlineData(" JOHN@example.com ")]
    public async Task HandleAsync_WithTheRightPassword_ReturnsAnAccessTokenAndAStoredRefreshToken(string email)
    {
        var result = await _handler.HandleAsync(new LoginCommand(email, Password), CancellationToken.None);

        result.Value!.AccessToken.ShouldBe(_token);
        var stored = _refreshTokens.Tokens.ShouldHaveSingleItem();
        stored.UserId.ShouldBe(_john.Id);
        stored.TokenHash.ShouldBe(SessionIssuer.Hash(result.Value.RefreshToken));
    }

    [Fact]
    public async Task HandleAsync_WithAWrongPassword_ReturnsTheGenericError()
    {
        var result = await _handler.HandleAsync(new LoginCommand("john@example.com", "Wrong#Password1"), CancellationToken.None);

        result.Error.ShouldBe(new UnauthorizedError(LoginHandler.InvalidCredentialsError));
        _tokenService.DidNotReceiveWithAnyArgs().CreateAccessToken(default!);
        _refreshTokens.Tokens.ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithAnUnknownEmail_ReturnsTheSameGenericError()
    {
        var result = await _handler.HandleAsync(new LoginCommand("mary@example.com", Password), CancellationToken.None);

        result.Error.ShouldBe(new UnauthorizedError(LoginHandler.InvalidCredentialsError));
        _refreshTokens.Tokens.ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithAnUnknownEmail_StillHashesThePasswordSoTheResponseTimeDoesNotRevealIt()
    {
        await _handler.HandleAsync(new LoginCommand("mary@example.com", Password), CancellationToken.None);

        _passwordHasher.Received(1).Hash(Password);
    }
}
