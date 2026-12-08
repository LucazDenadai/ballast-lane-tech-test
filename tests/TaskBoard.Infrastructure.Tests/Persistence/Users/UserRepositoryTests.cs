using Microsoft.EntityFrameworkCore;

using TaskBoard.Domain.Users;
using TaskBoard.Infrastructure.Persistence.Users;

namespace TaskBoard.Infrastructure.Tests.Persistence.Users;

[Collection(PostgresFixture.Collection)]
public sealed class UserRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    // Whole seconds: PostgreSQL keeps microseconds, .NET keeps 100-nanosecond ticks.
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    public Task InitializeAsync() => postgres.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task TryAddAsync_WithANewUser_StoresEveryField()
    {
        var user = User.Create("john@example.com", "John", "hash", Now);

        await using (var db = postgres.CreateDbContext())
        {
            (await new UserRepository(db).TryAddAsync(user, CancellationToken.None)).ShouldBeTrue();
        }

        await using var readDb = postgres.CreateDbContext();
        var stored = await readDb.Users.SingleAsync();
        stored.Id.ShouldBe(user.Id);
        stored.Email.ShouldBe("john@example.com");
        stored.Name.ShouldBe("John");
        stored.PasswordHash.ShouldBe("hash");
        stored.CreatedAt.ShouldBe(Now);
    }

    [Fact]
    public async Task TryAddAsync_WithAnEmailAlreadyRegistered_ReturnsFalseAndKeepsTheFirstUser()
    {
        await using (var db = postgres.CreateDbContext())
        {
            await new UserRepository(db).TryAddAsync(User.Create("john@example.com", "John", "hash", Now), CancellationToken.None);
        }

        await using (var db = postgres.CreateDbContext())
        {
            var added = await new UserRepository(db).TryAddAsync(
                User.Create("JOHN@example.com", "Other", "hash", Now), CancellationToken.None);

            added.ShouldBeFalse();
        }

        await using var readDb = postgres.CreateDbContext();
        (await readDb.Users.SingleAsync()).Name.ShouldBe("John");
    }

    [Theory]
    [InlineData("john@example.com")]
    [InlineData(" JOHN@Example.com ")]
    public async Task FindByEmailAsync_WithTheEmailInAnyCase_ReturnsTheUser(string email)
    {
        var user = await AddAsync(User.Create("john@example.com", "John", "hash", Now));

        await using var db = postgres.CreateDbContext();
        var found = await new UserRepository(db).FindByEmailAsync(email, CancellationToken.None);

        found.ShouldNotBeNull().Id.ShouldBe(user.Id);
    }

    [Fact]
    public async Task FindByEmailAsync_WithAnUnknownEmail_ReturnsNull()
    {
        await AddAsync(User.Create("john@example.com", "John", "hash", Now));

        await using var db = postgres.CreateDbContext();
        (await new UserRepository(db).FindByEmailAsync("mary@example.com", CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task FindByIdAsync_ReturnsTheUserOrNull()
    {
        var user = await AddAsync(User.Create("john@example.com", "John", "hash", Now));

        await using var db = postgres.CreateDbContext();
        var repository = new UserRepository(db);
        (await repository.FindByIdAsync(user.Id, CancellationToken.None)).ShouldNotBeNull().Email.ShouldBe("john@example.com");
        (await repository.FindByIdAsync(Guid.CreateVersion7(), CancellationToken.None)).ShouldBeNull();
    }

    private async Task<User> AddAsync(User user)
    {
        await using var db = postgres.CreateDbContext();
        (await new UserRepository(db).TryAddAsync(user, CancellationToken.None)).ShouldBeTrue();
        return user;
    }
}
