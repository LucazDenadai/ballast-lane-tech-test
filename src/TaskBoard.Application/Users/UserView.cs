using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Users;

/// <summary>What a client may see of a user: never the password hash.</summary>
public sealed record UserView(Guid Id, string Name, string Email)
{
    public static UserView From(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new UserView(user.Id, user.Name, user.Email);
    }
}
