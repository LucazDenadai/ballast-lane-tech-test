using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using TaskBoard.Application.Tasks;
using TaskBoard.Application.Users;
using TaskBoard.Infrastructure.Persistence;
using TaskBoard.Infrastructure.Persistence.Tasks;
using TaskBoard.Infrastructure.Persistence.Users;
using TaskBoard.Infrastructure.Security;

namespace TaskBoard.Infrastructure;

/// <summary>Wires the Application ports to their implementations; called by each host (ADR-0002).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? connectionString)
    {
        // Resolved per request, so hosts and tests that never touch the database need no connection string.
        services.AddDbContext<TaskBoardDbContext>(options => options.UseNpgsql(
            connectionString ?? throw new InvalidOperationException("The connection string 'TaskBoard' is missing.")));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
