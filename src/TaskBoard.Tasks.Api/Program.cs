using TaskBoard.Api.Shared;
using TaskBoard.Application.Tasks.CreateTask;
using TaskBoard.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddApiDefaults();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("TaskBoard"));
builder.Services.AddScoped<CreateTaskHandler>();

var app = builder.Build();
app.MapApiDefaults();
await app.RunAsync();
