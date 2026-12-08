using TaskBoard.Application.Users;

namespace TaskBoard.Infrastructure.Persistence;

/// <summary>The demo account and its sample board (FR-08, ADR-0003). Public by design: demo environments only.</summary>
public static class DemoData
{
    public const string Email = "demo@taskboard.dev";
    public const string Password = "Kanban#Board2026";

    public static Task SeedAsync(
        TaskBoardDbContext db, IPasswordHasher passwordHasher, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        _ = (db, passwordHasher, timeProvider, cancellationToken);
        return Task.CompletedTask;
    }
}
