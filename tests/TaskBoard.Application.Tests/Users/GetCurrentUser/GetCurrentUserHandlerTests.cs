using TaskBoard.Application.Common;
using TaskBoard.Application.Users;
using TaskBoard.Application.Users.GetCurrentUser;
using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Tests.Users.GetCurrentUser;

public class GetCurrentUserHandlerTests
{
    private readonly FakeUserRepository _users = new();

    [Fact]
    public async Task HandleAsync_WithAnExistingUser_ReturnsTheirView()
    {
        var john = User.Create("john@example.com", "John", "hash", DateTimeOffset.UnixEpoch);
        _users.Users.Add(john);

        var result = await new GetCurrentUserHandler(_users).HandleAsync(john.Id, CancellationToken.None);

        result.Value.ShouldBe(new UserView(john.Id, "John", "john@example.com"));
    }

    [Fact]
    public async Task HandleAsync_WhenTheUserNoLongerExists_ReturnsUnauthorized()
    {
        var result = await new GetCurrentUserHandler(_users).HandleAsync(Guid.CreateVersion7(), CancellationToken.None);

        result.Error.ShouldBeOfType<UnauthorizedError>();
    }
}
