using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaskBoard.Infrastructure.Persistence;

/// <summary>
/// Lets <c>dotnet ef migrations add</c> build the model without a host. Creating a migration never
/// connects, so the connection string only has to be well-formed.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TaskBoardDbContext>
{
    public TaskBoardDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<TaskBoardDbContext>().UseNpgsql("Host=localhost;Database=taskboard").Options);
}
