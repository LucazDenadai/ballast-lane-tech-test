using TaskBoard.Application.Common;

namespace TaskBoard.Application.Users.GetCurrentUser;

/// <summary>The authenticated user (FR-05, <c>GET /users/me</c>).</summary>
public sealed class GetCurrentUserHandler(IUserRepository users)
{
    public const string UnknownUserError = "The user of this token no longer exists.";

    public async Task<Result<UserView>> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);

        return user is null ? new UnauthorizedError(UnknownUserError) : UserView.From(user);
    }
}
