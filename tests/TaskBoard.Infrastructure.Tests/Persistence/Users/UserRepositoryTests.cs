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
}
