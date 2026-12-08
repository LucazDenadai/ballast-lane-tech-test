using Microsoft.EntityFrameworkCore;

using TaskBoard.Application.Users;
using TaskBoard.Domain.Tasks;
using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Persistence;

/// <summary>The demo account and its sample board (FR-08, ADR-0003). Public by design: demo environments only.</summary>
public static class DemoData
{
    public const string Email = "demo@taskboard.dev";
    public const string Password = "Kanban#Board2026";

    /// <summary>Idempotent: does nothing when the demo user already exists. Everything is saved in one transaction.</summary>
    public static async Task SeedAsync(
        TaskBoardDbContext db, IPasswordHasher passwordHasher, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (await db.Users.AnyAsync(user => user.Email == Email, cancellationToken))
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var demo = User.Create(Email, "Demo User", passwordHasher.Hash(Password), now);

        db.Users.Add(demo);
        db.Tasks.AddRange(
            TaskItem.Create(demo.Id, "Prepare the presentation", "User story, architecture, demo.", TaskItemStatus.ToDo, today.AddDays(1), now),
            TaskItem.Create(demo.Id, "Write the README", "Setup steps and demo credentials.", TaskItemStatus.ToDo, today.AddDays(3), now),
            TaskItem.Create(demo.Id, "Review the pull requests", null, TaskItemStatus.ToDo, null, now),
            TaskItem.Create(demo.Id, "Build the board screen", "Three columns, one per status.", TaskItemStatus.InProgress, today, now),
            TaskItem.Create(demo.Id, "Renew the TLS certificate", "Overdue on purpose, to show the highlight.", TaskItemStatus.InProgress, today.AddDays(-2), now),
            TaskItem.Create(demo.Id, "Design the database schema", null, TaskItemStatus.Done, today.AddDays(-5), now),
            TaskItem.Create(demo.Id, "Set up the solution", "Clean Architecture projects and tests.", TaskItemStatus.Done, null, now));

        await db.SaveChangesAsync(cancellationToken);
    }
}
