namespace TaskBoard.Application.Users.SignUp;

public static class PasswordPolicy
{
    public const int MinLength = 12;
    public const int MaxLength = 128;

    public const string LengthError = "Use 12 to 128 characters.";
    public const string UpperCaseError = "Add an upper-case letter.";
    public const string LowerCaseError = "Add a lower-case letter.";
    public const string DigitError = "Add a digit.";
    public const string SymbolError = "Add a symbol.";
    public const string CommonPasswordError = "This password is too common.";
    public const string ContainsEmailError = "Do not use your email in the password.";

    public static IReadOnlyList<string> Check(string password, string email) => [];
}
