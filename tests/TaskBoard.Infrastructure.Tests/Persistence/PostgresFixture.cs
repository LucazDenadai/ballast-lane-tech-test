using Microsoft.EntityFrameworkCore;

using TaskBoard.Infrastructure.Persistence;

using Testcontainers.PostgreSql;

namespace TaskBoard.Infrastructure.Tests.Persistence;

/// <summary>
/// One throw-away PostgreSQL per test run, migrated once with the real migrations (ADR-0006).
/// Tests call <see cref="ResetAsync"/> first, so each one starts from empty tables.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Collection = "PostgreSQL";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public TaskBoardDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<TaskBoardDbContext>().UseNpgsql(_container.GetConnectionString()).Options);

    public async Task ResetAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE users CASCADE");
    }
}

[CollectionDefinition(PostgresFixture.Collection)]
public sealed class PostgresCollectionDefinition : ICollectionFixture<PostgresFixture>;
