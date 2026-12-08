// Applies the database migrations (ADR-0003); the API hosts never migrate.
// With Seed:DemoData = true (Development, Docker Compose) it also seeds the demo account (FR-08).
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using TaskBoard.Application.Users;
using TaskBoard.Infrastructure;
using TaskBoard.Infrastructure.Persistence;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("TaskBoard"));

using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();
var services = scope.ServiceProvider;
var db = services.GetRequiredService<TaskBoardDbContext>();

await db.Database.MigrateAsync();

if (builder.Configuration.GetValue<bool>("Seed:DemoData"))
{
    await DemoData.SeedAsync(db, services.GetRequiredService<IPasswordHasher>(), TimeProvider.System, CancellationToken.None);
}
