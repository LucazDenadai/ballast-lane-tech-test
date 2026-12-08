using TaskBoard.Application.Common;
using TaskBoard.Application.Users.Sessions;

namespace TaskBoard.Application.Users.Login;

/// <summary>Logs a user in (FR-04) and starts a session: a short-lived access token plus a refresh token (ADR-0004).</summary>
public sealed class LoginHandler(
    IUserRepository users, IPasswordHasher passwordHasher, SessionIssuer sessionIssuer, IRefreshTokenRepository refreshTokens)
{
    /// <summary>The same message for an unknown email and a wrong password, so the API does not reveal which emails exist.</summary>
    public const string InvalidCredentialsError = "The email or password is incorrect.";

    public async Task<Result<SessionTokens>> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await users.FindByEmailAsync(command.Email, cancellationToken);
        if (user is null)
        {
            // Spends the same hashing time as a real check, so response times do not reveal unknown emails.
            _ = passwordHasher.Hash(command.Password);
            return new UnauthorizedError(InvalidCredentialsError);
        }

        if (!passwordHasher.Verify(user.PasswordHash, command.Password))
        {
            return new UnauthorizedError(InvalidCredentialsError);
        }

        var (tokens, stored) = sessionIssuer.Issue(user);
        await refreshTokens.AddAsync(stored, cancellationToken);
        return tokens;
    }
}
