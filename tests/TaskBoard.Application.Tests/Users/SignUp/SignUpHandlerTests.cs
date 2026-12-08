using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using TaskBoard.Application.Common;
using TaskBoard.Application.Users;
using TaskBoard.Application.Users.SignUp;

namespace TaskBoard.Application.Tests.Users.SignUp;

public class SignUpHandlerTests
{
    private const string StrongPassword = "Kanban#Board2026";
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeUserRepository _users = new();
    private readonly IPasswordHasher _passwordHasher = Substitute.For<IPasswordHasher>();
    private readonly SignUpHandler _handler;

    public SignUpHandlerTests()
    {
        _passwordHasher.Hash(Arg.Any<string>()).Returns(call => $"hashed:{call.Arg<string>()}");
        _handler = new SignUpHandler(_users, _passwordHasher, new FakeTimeProvider(Now));
    }

    [Fact]
    public async Task HandleAsync_WithValidData_StoresTheUserWithAHashedPassword()
    {
        await _handler.HandleAsync(new SignUpCommand(" John ", "John@Example.com", StrongPassword), CancellationToken.None);

        var user = _users.Users.ShouldHaveSingleItem();
        user.Name.ShouldBe("John");
        user.Email.ShouldBe("john@example.com");
        user.PasswordHash.ShouldBe($"hashed:{StrongPassword}");
        user.CreatedAt.ShouldBe(Now);
    }

    [Fact]
    public async Task HandleAsync_WithValidData_ReturnsTheNewUser()
    {
        var result = await _handler.HandleAsync(new SignUpCommand("John", "john@example.com", StrongPassword), CancellationToken.None);

        result.Value.ShouldBe(new UserView(_users.Users.Single().Id, "John", "john@example.com"));
    }

    [Fact]
    public async Task HandleAsync_WithInvalidFields_ReturnsAnErrorForEachFieldAndStoresNothing()
    {
        var result = await _handler.HandleAsync(new SignUpCommand(" ", "not-an-email", "weak"), CancellationToken.None);

        var error = result.Error.ShouldBeOfType<ValidationError>();
        error.Fields.Keys.ShouldBe(["name", "email", "password"], ignoreOrder: true);
        _users.Users.ShouldBeEmpty();
        _passwordHasher.DidNotReceiveWithAnyArgs().Hash(default!);
    }

    [Fact]
    public async Task HandleAsync_WithAWeakPassword_ReturnsEveryBrokenPasswordRule()
    {
        var result = await _handler.HandleAsync(new SignUpCommand("John", "john@example.com", "john"), CancellationToken.None);

        var error = result.Error.ShouldBeOfType<ValidationError>();
        error.Fields["password"].ShouldBe(PasswordPolicy.Check("john", "john@example.com"));
    }

    [Fact]
    public async Task HandleAsync_WithAnEmailAlreadyRegisteredInAnyCase_ReturnsAConflict()
    {
        await _handler.HandleAsync(new SignUpCommand("John", "john@example.com", StrongPassword), CancellationToken.None);

        var result = await _handler.HandleAsync(new SignUpCommand("Other", "JOHN@example.com", StrongPassword), CancellationToken.None);

        result.Error.ShouldBeOfType<ConflictError>();
        _users.Users.ShouldHaveSingleItem().Name.ShouldBe("John");
    }
}
