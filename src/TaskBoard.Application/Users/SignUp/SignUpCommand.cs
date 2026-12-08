namespace TaskBoard.Application.Users.SignUp;

public sealed record SignUpCommand(string Name, string Email, string Password);
