using TaskBoard.Application.Common;

namespace TaskBoard.Application.Users.GetCurrentUser;

public sealed class GetCurrentUserHandler(IUserRepository users)
{
    public Task<Result<UserView>> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        _ = (users, userId, cancellationToken);
        return Task.FromResult<Result<UserView>>(new ConflictError("Not implemented yet."));
    }
}
