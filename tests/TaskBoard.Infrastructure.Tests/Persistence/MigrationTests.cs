using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Infrastructure.Tests.Persistence;

/// <summary>The schema the migrations create, as PostgreSQL reports it (ADR-0003).</summary>
[Collection(PostgresFixture.Collection)]
public sealed class MigrationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Migrations_CreateTheUsersTableWithAPrimaryKeyAndAUniqueEmail()
    {
        await using var db = postgres.CreateDbContext();

        var indexes = await db.Database
            .SqlQueryRaw<string>("SELECT indexdef AS \"Value\" FROM pg_indexes WHERE tablename = 'users'")
            .ToListAsync();

        indexes.ShouldContain("CREATE UNIQUE INDEX pk_users ON public.users USING btree (id)");
        indexes.ShouldContain("CREATE UNIQUE INDEX ix_users_email ON public.users USING btree (email)");
    }
}
