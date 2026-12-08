using TaskBoard.Application.Common;
using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Users.SignUp;

/// <summary>Creates an account (FR-03): validates every field, hashes the password, stores the user.</summary>
public sealed class SignUpHandler(IUserRepository users, IPasswordHasher passwordHasher, TimeProvider timeProvider)
{
    public static readonly string NameError = $"Enter your name, up to {User.NameMaxLength} characters.";
    public const string EmailError = "Enter a valid email address.";
    public const string DuplicateEmailError = "This email is already registered.";

    public async Task<Result<UserView>> HandleAsync(SignUpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Validated before hashing, so an invalid or oversized password is never hashed (ADR-0004).
        if (Validate(command) is { Count: > 0 } fields)
        {
            return new ValidationError(fields);
        }

        var user = User.Create(command.Email, command.Name, passwordHasher.Hash(command.Password), timeProvider.GetUtcNow());

        // The unique email index decides, so two simultaneous sign-ups cannot both succeed (ADR-0003).
        return await users.TryAddAsync(user, cancellationToken)
            ? UserView.From(user)
            : new ConflictError(DuplicateEmailError);
    }

    private static Dictionary<string, string[]> Validate(SignUpCommand command)
    {
        var fields = new Dictionary<string, string[]>();

        if (!User.IsValidName(command.Name))
        {
            fields["name"] = [NameError];
        }

        if (!User.IsValidEmail(command.Email))
        {
            fields["email"] = [EmailError];
        }

        if (PasswordPolicy.Check(command.Password, command.Email) is { Count: > 0 } passwordErrors)
        {
            fields["password"] = [.. passwordErrors];
        }

        return fields;
    }
}
