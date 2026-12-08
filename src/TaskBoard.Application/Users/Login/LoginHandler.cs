using TaskBoard.Application.Common;

namespace TaskBoard.Application.Users.Login;

public sealed class LoginHandler(IUserRepository users, IPasswordHasher passwordHasher, ITokenService tokenService)
{
    public const string InvalidCredentialsError = "The email or password is incorrect.";

    public Task<Result<AccessToken>> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        _ = (users, passwordHasher, tokenService, command, cancellationToken);
        return Task.FromResult<Result<AccessToken>>(new ConflictError("Not implemented yet."));
    }
}
