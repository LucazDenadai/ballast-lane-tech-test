namespace TaskBoard.Users.Api.Auth;

/// <summary>The login body. Missing fields bind as null and fail like any other bad credential.</summary>
public sealed record LoginRequest(string? Email, string? Password);
