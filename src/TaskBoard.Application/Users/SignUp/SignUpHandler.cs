using TaskBoard.Application.Common;

namespace TaskBoard.Application.Users.SignUp;

public sealed class SignUpHandler(IUserRepository users, IPasswordHasher passwordHasher, TimeProvider timeProvider)
{
    public Task<Result<UserView>> HandleAsync(SignUpCommand command, CancellationToken cancellationToken)
    {
        _ = (users, passwordHasher, timeProvider, command, cancellationToken);
        return Task.FromResult<Result<UserView>>(new ConflictError("Not implemented yet."));
    }
}
