using Microsoft.EntityFrameworkCore;

using TaskBoard.Domain.Tasks;
using TaskBoard.Domain.Users;
using TaskBoard.Infrastructure.Persistence.Tasks;
using TaskBoard.Infrastructure.Persistence.Users;

namespace TaskBoard.Infrastructure.Tests.Persistence.Tasks;

[Collection(PostgresFixture.Collection)]
public sealed class TaskRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    // Whole seconds: PostgreSQL keeps microseconds, .NET keeps 100-nanosecond ticks.
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly User _owner = User.Create("john@example.com", "John", "hash", Now);

    public async Task InitializeAsync()
    {
        await postgres.ResetAsync();
        await using var db = postgres.CreateDbContext();
        await new UserRepository(db).TryAddAsync(_owner, CancellationToken.None);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task AddAsync_StoresEveryField()
    {
        var task = TaskItem.Create(_owner.Id, "Write the README", "Setup steps", TaskItemStatus.InProgress, new DateOnly(2026, 12, 9), Now);

        await using (var db = postgres.CreateDbContext())
        {
            await new TaskRepository(db).AddAsync(task, CancellationToken.None);
        }

        await using var readDb = postgres.CreateDbContext();
        var stored = await readDb.Tasks.SingleAsync();
        stored.Id.ShouldBe(task.Id);
        stored.OwnerId.ShouldBe(_owner.Id);
        stored.Title.ShouldBe("Write the README");
        stored.Description.ShouldBe("Setup steps");
        stored.Status.ShouldBe(TaskItemStatus.InProgress);
        stored.DueDate.ShouldBe(new DateOnly(2026, 12, 9));
        stored.CreatedAt.ShouldBe(Now);
        stored.UpdatedAt.ShouldBe(Now);
    }

    [Fact]
    public async Task AddAsync_StoresTheStatusAsItsName()
    {
        await using (var db = postgres.CreateDbContext())
        {
            await new TaskRepository(db).AddAsync(TaskItem.Create(_owner.Id, "Title", null, TaskItemStatus.Done, null, Now), CancellationToken.None);
        }

        await using var readDb = postgres.CreateDbContext();
        var status = await readDb.Database.SqlQueryRaw<string>("SELECT status AS \"Value\" FROM tasks").SingleAsync();
        status.ShouldBe("Done");
    }

    [Fact]
    public async Task AddAsync_ForAnOwnerThatDoesNotExist_IsRejectedByTheForeignKey()
    {
        await using var db = postgres.CreateDbContext();

        await Should.ThrowAsync<DbUpdateException>(() => new TaskRepository(db).AddAsync(
            TaskItem.Create(Guid.CreateVersion7(), "Orphan", null, TaskItemStatus.ToDo, null, Now), CancellationToken.None));
    }
}
