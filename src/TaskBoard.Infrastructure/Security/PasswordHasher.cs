using Microsoft.AspNetCore.Identity;

using TaskBoard.Application.Users;

namespace TaskBoard.Infrastructure.Security;

/// <summary>
/// The <c>IPasswordHasher</c> port backed by ASP.NET Core Identity's hasher (PBKDF2, salted, versioned format),
/// without the rest of Identity (ADR-0004).
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    // Identity's hasher takes a user, but its default algorithm never reads it.
    private static readonly object NoUser = new();

    private readonly PasswordHasher<object> _identityHasher = new();

    public string Hash(string password) => _identityHasher.HashPassword(NoUser, password);

    /// <summary>A hash in an older format still verifies; malformed hashes never do.</summary>
    public bool Verify(string passwordHash, string password)
    {
        try
        {
            return _identityHasher.VerifyHashedPassword(NoUser, passwordHash, password) is not PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
