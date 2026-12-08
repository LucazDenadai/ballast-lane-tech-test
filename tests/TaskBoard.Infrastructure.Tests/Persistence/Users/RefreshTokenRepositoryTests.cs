using Microsoft.EntityFrameworkCore;

using TaskBoard.Domain.Users;
using TaskBoard.Infrastructure.Persistence.Users;

namespace TaskBoard.Infrastructure.Tests.Persistence.Users;

[Collection(PostgresFixture.Collection)]
public sealed class RefreshTokenRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    // Whole seconds: PostgreSQL keeps microseconds, .NET keeps 100-nanosecond ticks.
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private readonly User _john = User.Create("john@example.com", "John", "hash", Now);
    private readonly User _mary = User.Create("mary@example.com", "Mary", "hash", Now);

    public async Task InitializeAsync()
    {
        await postgres.ResetAsync();
        await using var db = postgres.CreateDbContext();
        await new UserRepository(db).TryAddAsync(_john, CancellationToken.None);
        await new UserRepository(db).TryAddAsync(_mary, CancellationToken.None);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task AddAsync_ThenFindByHash_ReturnsEveryField()
    {
        var token = await AddAsync(_john, 'a');

        var stored = await FindAsync(token.TokenHash);

        stored.ShouldNotBeNull();
        stored.Id.ShouldBe(token.Id);
        stored.UserId.ShouldBe(_john.Id);
        stored.CreatedAt.ShouldBe(Now);
        stored.ExpiresAt.ShouldBe(Now + Lifetime);
        stored.RevokedAt.ShouldBeNull();
        stored.ReplacedById.ShouldBeNull();
    }

    [Fact]
    public async Task FindByHashAsync_WithAnUnknownHash_ReturnsNull()
    {
        await AddAsync(_john, 'a');

        (await FindAsync(new string('b', RefreshToken.TokenHashLength))).ShouldBeNull();
    }

    [Fact]
    public async Task TryRevokeAsync_RevokesAndLinksTheReplacement()
    {
        var token = await AddAsync(_john, 'a');
        var replacement = await AddAsync(_john, 'b');

        await using (var db = postgres.CreateDbContext())
        {
            (await new RefreshTokenRepository(db).TryRevokeAsync(token.Id, Now.AddHours(1), replacement.Id, CancellationToken.None))
                .ShouldBeTrue();
        }

        var stored = await FindAsync(token.TokenHash);
        stored!.RevokedAt.ShouldBe(Now.AddHours(1));
        stored.ReplacedById.ShouldBe(replacement.Id);
        stored.IsActive(Now.AddHours(1)).ShouldBeFalse();
    }

    [Fact]
    public async Task TryRevokeAsync_CalledTwiceAtTheSameTime_SucceedsOnce()
    {
        var token = await AddAsync(_john, 'a');

        await using var first = postgres.CreateDbContext();
        await using var second = postgres.CreateDbContext();
        var results = await Task.WhenAll(
            new RefreshTokenRepository(first).TryRevokeAsync(token.Id, Now, null, CancellationToken.None),
            new RefreshTokenRepository(second).TryRevokeAsync(token.Id, Now, null, CancellationToken.None));

        results.Count(revoked => revoked).ShouldBe(1);
    }

    [Fact]
    public async Task RevokeAllAsync_RevokesOnlyThatUsersTokensAndKeepsEarlierRevocations()
    {
        var johnFirst = await AddAsync(_john, 'a');
        var johnSecond = await AddAsync(_john, 'b');
        var mary = await AddAsync(_mary, 'c');
        await using (var db = postgres.CreateDbContext())
        {
            await new RefreshTokenRepository(db).TryRevokeAsync(johnFirst.Id, Now, null, CancellationToken.None);
        }

        await using (var db = postgres.CreateDbContext())
        {
            await new RefreshTokenRepository(db).RevokeAllAsync(_john.Id, Now.AddHours(1), CancellationToken.None);
        }

        (await FindAsync(johnFirst.TokenHash))!.RevokedAt.ShouldBe(Now);
        (await FindAsync(johnSecond.TokenHash))!.RevokedAt.ShouldBe(Now.AddHours(1));
        (await FindAsync(mary.TokenHash))!.IsActive(Now.AddHours(1)).ShouldBeTrue();
    }

    [Fact]
    public async Task AddAsync_WithAHashAlreadyStored_IsRejectedByTheUniqueIndex()
    {
        await AddAsync(_john, 'a');

        await Should.ThrowAsync<DbUpdateException>(() => AddAsync(_mary, 'a'));
    }

    [Fact]
    public async Task DeletingAUser_DeletesTheirTokens()
    {
        var token = await AddAsync(_john, 'a');

        await using (var db = postgres.CreateDbContext())
        {
            await db.Users.Where(user => user.Id == _john.Id).ExecuteDeleteAsync();
        }

        (await FindAsync(token.TokenHash)).ShouldBeNull();
    }

    private async Task<RefreshToken> AddAsync(User user, char hashDigit)
    {
        var token = RefreshToken.Create(user.Id, new string(hashDigit, RefreshToken.TokenHashLength), Now, Lifetime);
        await using var db = postgres.CreateDbContext();
        await new RefreshTokenRepository(db).AddAsync(token, CancellationToken.None);
        return token;
    }

    private async Task<RefreshToken?> FindAsync(string tokenHash)
    {
        await using var db = postgres.CreateDbContext();
        return await new RefreshTokenRepository(db).FindByHashAsync(tokenHash, CancellationToken.None);
    }
}
