namespace TaskBoard.Domain.Users;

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

    public string Email { get; }

    public string Name { get; }

    public string PasswordHash { get; }

    public DateTimeOffset CreatedAt { get; }

    public static bool IsValidEmail(string email) => throw new NotImplementedException();

    public static bool IsValidName(string name) => throw new NotImplementedException();

    public static User Create(string email, string name, string passwordHash, DateTimeOffset createdAt) =>
        new(Guid.Empty, email, name, passwordHash, createdAt);
}
