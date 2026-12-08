namespace TaskBoard.Application.Users;

/// <summary>One-way password hashing (ADR-0004). The hash never leaves the server.</summary>
public interface IPasswordHasher
{
    string Hash(string password);
}
