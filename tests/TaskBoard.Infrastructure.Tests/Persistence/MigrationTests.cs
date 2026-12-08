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

    [Fact]
    public async Task Migrations_CreateTheTasksTableWithAPrimaryKeyAndAnOwnerIndex()
    {
        await using var db = postgres.CreateDbContext();

        var indexes = await db.Database
            .SqlQueryRaw<string>("SELECT indexdef AS \"Value\" FROM pg_indexes WHERE tablename = 'tasks'")
            .ToListAsync();

        indexes.ShouldContain("CREATE UNIQUE INDEX pk_tasks ON public.tasks USING btree (id)");
        indexes.ShouldContain("CREATE INDEX ix_tasks_owner_id ON public.tasks USING btree (owner_id)");
    }

    [Fact]
    public async Task Migrations_CreateTheRefreshTokensTableWithAUniqueHashAndAUserIndex()
    {
        await using var db = postgres.CreateDbContext();

        var indexes = await db.Database
            .SqlQueryRaw<string>("SELECT indexdef AS \"Value\" FROM pg_indexes WHERE tablename = 'refresh_tokens'")
            .ToListAsync();

        indexes.ShouldContain("CREATE UNIQUE INDEX pk_refresh_tokens ON public.refresh_tokens USING btree (id)");
        indexes.ShouldContain("CREATE UNIQUE INDEX ix_refresh_tokens_token_hash ON public.refresh_tokens USING btree (token_hash)");
        indexes.ShouldContain("CREATE INDEX ix_refresh_tokens_user_id ON public.refresh_tokens USING btree (user_id)");
    }
}
