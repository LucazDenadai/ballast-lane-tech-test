using TaskBoard.Application.Common;

namespace TaskBoard.Application.Users.Login;

/// <summary>Logs a user in (FR-04) and returns a short-lived access token (ADR-0004).</summary>
public sealed class LoginHandler(IUserRepository users, IPasswordHasher passwordHasher, ITokenService tokenService)
{
    /// <summary>The same message for an unknown email and a wrong password, so the API does not reveal which emails exist.</summary>
    public const string InvalidCredentialsError = "The email or password is incorrect.";

    public async Task<Result<AccessToken>> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await users.FindByEmailAsync(command.Email, cancellationToken);
        if (user is null)
        {
            // Spends the same hashing time as a real check, so response times do not reveal unknown emails.
            _ = passwordHasher.Hash(command.Password);
            return new UnauthorizedError(InvalidCredentialsError);
        }

        return passwordHasher.Verify(user.PasswordHash, command.Password)
            ? tokenService.CreateAccessToken(user)
            : new UnauthorizedError(InvalidCredentialsError);
    }
}
