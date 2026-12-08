// Applies the database migrations (ADR-0003); the API hosts never migrate.
// Seeding the demo data is added in issue #12.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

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
await scope.ServiceProvider.GetRequiredService<TaskBoardDbContext>().Database.MigrateAsync();
