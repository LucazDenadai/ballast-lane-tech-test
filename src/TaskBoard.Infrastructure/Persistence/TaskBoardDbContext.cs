using Microsoft.EntityFrameworkCore;

using TaskBoard.Domain.Tasks;
using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Persistence;

/// <summary>The one database of both APIs (ADR-0003). Mappings live next to each feature's repository.</summary>
public sealed class TaskBoardDbContext(DbContextOptions<TaskBoardDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaskBoardDbContext).Assembly);
}
