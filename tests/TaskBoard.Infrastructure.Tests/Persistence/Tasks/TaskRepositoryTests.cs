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
    public async Task ListByOwnerAsync_ReturnsOnlyTheOwnersTasksInBoardOrder()
    {
        var someoneElse = User.Create("mary@example.com", "Mary", "hash", Now);
        await using (var db = postgres.CreateDbContext())
        {
            await new UserRepository(db).TryAddAsync(someoneElse, CancellationToken.None);
        }

        var noDueDate = await AddAsync(_owner.Id, "No due date", null, Now);
        var later = await AddAsync(_owner.Id, "Later", new DateOnly(2026, 12, 20), Now);
        var soonOlder = await AddAsync(_owner.Id, "Soon, older", new DateOnly(2026, 12, 10), Now);
        var soonNewer = await AddAsync(_owner.Id, "Soon, newer", new DateOnly(2026, 12, 10), Now.AddMinutes(1));
        await AddAsync(someoneElse.Id, "Not mine", new DateOnly(2026, 12, 9), Now);

        await using var readDb = postgres.CreateDbContext();
        var tasks = await new TaskRepository(readDb).ListByOwnerAsync(_owner.Id, CancellationToken.None);

        tasks.Select(task => task.Id).ShouldBe([soonOlder.Id, soonNewer.Id, later.Id, noDueDate.Id]);
    }

    [Fact]
    public async Task FindAsync_ReturnsTheTaskOnlyToItsOwner()
    {
        var task = await AddAsync(_owner.Id, "Mine", null, Now);

        await using var db = postgres.CreateDbContext();
        var repository = new TaskRepository(db);
        (await repository.FindAsync(task.Id, _owner.Id, CancellationToken.None)).ShouldNotBeNull().Title.ShouldBe("Mine");
        (await repository.FindAsync(task.Id, Guid.CreateVersion7(), CancellationToken.None)).ShouldBeNull();
        (await repository.FindAsync(Guid.CreateVersion7(), _owner.Id, CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task UpdateAsync_SavesTheChangesOfAFoundTask()
    {
        var task = await AddAsync(_owner.Id, "Old", null, Now);

        await using (var db = postgres.CreateDbContext())
        {
            var repository = new TaskRepository(db);
            var found = (await repository.FindAsync(task.Id, _owner.Id, CancellationToken.None)).ShouldNotBeNull();
            found.Update("New", "Text", TaskItemStatus.Done, new DateOnly(2026, 12, 31), Now.AddHours(1));
            await repository.UpdateAsync(found, CancellationToken.None);
        }

        await using var readDb = postgres.CreateDbContext();
        var stored = await readDb.Tasks.SingleAsync();
        stored.Title.ShouldBe("New");
        stored.Description.ShouldBe("Text");
        stored.Status.ShouldBe(TaskItemStatus.Done);
        stored.DueDate.ShouldBe(new DateOnly(2026, 12, 31));
        stored.UpdatedAt.ShouldBe(Now.AddHours(1));
    }

    [Fact]
    public async Task DeleteAsync_DeletesOnlyTheOwnersTask()
    {
        var task = await AddAsync(_owner.Id, "Mine", null, Now);

        await using (var db = postgres.CreateDbContext())
        {
            var repository = new TaskRepository(db);
            (await repository.DeleteAsync(task.Id, Guid.CreateVersion7(), CancellationToken.None)).ShouldBeFalse();
            (await repository.DeleteAsync(task.Id, _owner.Id, CancellationToken.None)).ShouldBeTrue();
            (await repository.DeleteAsync(task.Id, _owner.Id, CancellationToken.None)).ShouldBeFalse();
        }

        await using var readDb = postgres.CreateDbContext();
        (await readDb.Tasks.AnyAsync()).ShouldBeFalse();
    }

    [Fact]
    public async Task AddAsync_ForAnOwnerThatDoesNotExist_IsRejectedByTheForeignKey()
    {
        await using var db = postgres.CreateDbContext();

        await Should.ThrowAsync<DbUpdateException>(() => new TaskRepository(db).AddAsync(
            TaskItem.Create(Guid.CreateVersion7(), "Orphan", null, TaskItemStatus.ToDo, null, Now), CancellationToken.None));
    }

    private async Task<TaskItem> AddAsync(Guid ownerId, string title, DateOnly? dueDate, DateTimeOffset createdAt)
    {
        var task = TaskItem.Create(ownerId, title, null, TaskItemStatus.ToDo, dueDate, createdAt);
        await using var db = postgres.CreateDbContext();
        await new TaskRepository(db).AddAsync(task, CancellationToken.None);
        return task;
    }
}
