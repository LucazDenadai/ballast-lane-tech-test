using Microsoft.EntityFrameworkCore;

using Npgsql;

using TaskBoard.Application.Users;
using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Persistence.Users;

public sealed class UserRepository(TaskBoardDbContext db) : IUserRepository
{
    public async Task<bool> TryAddAsync(User user, CancellationToken cancellationToken)
    {
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: UserConfiguration.EmailIndex,
        })
        {
            // The unique index is the source of truth, so two simultaneous sign-ups cannot both win.
            db.Entry(user).State = EntityState.Detached;
            return false;
        }
    }

    public Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        // Emails are stored normalized, so the lookup normalizes too and uses the unique index.
        var normalized = User.NormalizeEmail(email);
        return db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Email == normalized, cancellationToken);
    }

    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == id, cancellationToken);
}
