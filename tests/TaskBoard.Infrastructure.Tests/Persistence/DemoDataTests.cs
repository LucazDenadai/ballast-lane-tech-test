using Microsoft.EntityFrameworkCore;

using TaskBoard.Application.Users.SignUp;
using TaskBoard.Domain.Tasks;
using TaskBoard.Infrastructure.Persistence;
using TaskBoard.Infrastructure.Security;

namespace TaskBoard.Infrastructure.Tests.Persistence;

[Collection(PostgresFixture.Collection)]
public sealed class DemoDataTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly PasswordHasher _passwordHasher = new();

    public Task InitializeAsync() => postgres.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void Password_SatisfiesThePasswordPolicy() =>
        PasswordPolicy.Check(DemoData.Password, DemoData.Email).ShouldBeEmpty();

    [Fact]
    public async Task SeedAsync_OnAnEmptyDatabase_CreatesTheDemoUserWithABoardInEveryColumn()
    {
        await SeedAsync();

        await using var db = postgres.CreateDbContext();
        var user = await db.Users.SingleAsync();
        user.Email.ShouldBe(DemoData.Email);
        _passwordHasher.Verify(user.PasswordHash, DemoData.Password).ShouldBeTrue();

        var tasks = await db.Tasks.Where(task => task.OwnerId == user.Id).ToListAsync();
        tasks.Select(task => task.Status).Distinct().ShouldBe(Enum.GetValues<TaskItemStatus>(), ignoreOrder: true);
    }

    [Fact]
    public async Task SeedAsync_RunTwice_CreatesNoDuplicates()
    {
        await SeedAsync();
        int tasksAfterFirstRun;
        await using (var db = postgres.CreateDbContext())
        {
            tasksAfterFirstRun = await db.Tasks.CountAsync();
        }

        await SeedAsync();

        await using var readDb = postgres.CreateDbContext();
        (await readDb.Users.CountAsync()).ShouldBe(1);
        (await readDb.Tasks.CountAsync()).ShouldBe(tasksAfterFirstRun);
    }

    private async Task SeedAsync()
    {
        await using var db = postgres.CreateDbContext();
        await DemoData.SeedAsync(db, _passwordHasher, TimeProvider.System, CancellationToken.None);
    }
}
