namespace TaskBoard.Domain.Users;

/// <summary>
/// A person who owns a task board (ADR-0001). Always valid: <see cref="Create"/> rejects invalid data,
/// and the use cases check <see cref="IsValidEmail"/> and <see cref="IsValidName"/> first to report errors.
/// </summary>
public sealed class User
{
    public const int EmailMaxLength = 254;
    public const int NameMaxLength = 100;

    private User(Guid id, string email, string name, string passwordHash, DateTimeOffset createdAt)
    {
        Id = id;
        Email = email;
        Name = name;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }

    /// <summary>Lower-case and trimmed, so it is unique regardless of how it was typed (ADR-0004).</summary>
    public string Email { get; }

    public string Name { get; }

    public string PasswordHash { get; }

    public DateTimeOffset CreatedAt { get; }

    public static string NormalizeEmail(string email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return email.Trim().ToLowerInvariant();
    }

    /// <summary>One <c>@</c> between a non-empty local part and domain, no spaces, at most 254 characters.</summary>
    public static bool IsValidEmail(string email)
    {
        var normalized = NormalizeEmail(email);
        var at = normalized.IndexOf('@', StringComparison.Ordinal);

        return normalized.Length <= EmailMaxLength
            && at > 0
            && at == normalized.LastIndexOf('@')
            && at < normalized.Length - 1
            && !normalized.Any(char.IsWhiteSpace);
    }

    public static bool IsValidName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var trimmed = name.Trim();
        return trimmed.Length is > 0 and <= NameMaxLength;
    }

    public static User Create(string email, string name, string passwordHash, DateTimeOffset createdAt)
    {
        if (!IsValidEmail(email))
        {
            throw new ArgumentException("The email is not valid.", nameof(email));
        }

        if (!IsValidName(name))
        {
            throw new ArgumentException("The name is not valid.", nameof(name));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        return new User(Guid.CreateVersion7(), NormalizeEmail(email), name.Trim(), passwordHash, createdAt);
    }
}
