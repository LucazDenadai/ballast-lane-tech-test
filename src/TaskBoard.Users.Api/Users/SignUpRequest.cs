namespace TaskBoard.Users.Api.Users;

/// <summary>The sign-up body. Missing fields bind as null and are reported by the use case, field by field.</summary>
public sealed record SignUpRequest(string? Name, string? Email, string? Password);
