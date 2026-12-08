using TaskBoard.Application.Users;

namespace TaskBoard.Infrastructure.Security;

public sealed class PasswordHasher : IPasswordHasher
{
    public string Hash(string password) => password;
}
