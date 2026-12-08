namespace TaskBoard.Application.Users.SignUp;

/// <summary>
/// The strong password policy of ADR-0004. Every rule is checked and every broken one is returned,
/// so the user can fix everything in one go. The password is used exactly as typed: never trimmed.
/// </summary>
public static class PasswordPolicy
{
    /// <summary>Counted in UTF-16 code units, like every .NET string length: an emoji counts as two.</summary>
    public const int MinLength = 12;

    /// <summary>Caps the hashing cost of a single request (ADR-0004).</summary>
    public const int MaxLength = 128;

    public static readonly string LengthError = $"Use {MinLength} to {MaxLength} characters.";
    public const string UpperCaseError = "Add an upper-case letter.";
    public const string LowerCaseError = "Add a lower-case letter.";
    public const string DigitError = "Add a digit.";
    public const string SymbolError = "Add a symbol.";
    public const string CommonPasswordError = "This password is too common.";
    public const string ContainsEmailError = "Do not use your email in the password.";

    /// <summary>Shorter local parts (<c>jo@x.com</c>) would forbid too many unrelated passwords.</summary>
    private const int MinEmailLocalPartToCheck = 3;

    private static readonly HashSet<string> CommonPasswords = LoadCommonPasswords();

    private static readonly (Func<string, string, bool> IsBroken, string Error)[] Rules =
    [
        ((password, _) => password.Length is < MinLength or > MaxLength, LengthError),
        ((password, _) => !password.Any(char.IsUpper), UpperCaseError),
        ((password, _) => !password.Any(char.IsLower), LowerCaseError),
        ((password, _) => !password.Any(char.IsDigit), DigitError),
        ((password, _) => password.All(char.IsLetterOrDigit), SymbolError),
        ((password, _) => CommonPasswords.Contains(password), CommonPasswordError),
        (ContainsEmailLocalPart, ContainsEmailError),
    ];

    public static IReadOnlyList<string> Check(string password, string email)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(email);

        return [.. Rules.Where(rule => rule.IsBroken(password, email)).Select(rule => rule.Error)];
    }

    private static bool ContainsEmailLocalPart(string password, string email)
    {
        var at = email.IndexOf('@', StringComparison.Ordinal);
        var localPart = at > 0 ? email[..at].Trim() : "";

        return localPart.Length >= MinEmailLocalPartToCheck
            && password.Contains(localPart, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A small embedded sample of the most-guessed passwords that would still pass the other rules.
    /// Checking breached-password services online is out of scope (ADR-0004).
    /// </summary>
    private static HashSet<string> LoadCommonPasswords()
    {
        using var stream = typeof(PasswordPolicy).Assembly.GetManifestResourceStream("common-passwords.txt")
            ?? throw new InvalidOperationException("The common-passwords.txt resource is missing.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
