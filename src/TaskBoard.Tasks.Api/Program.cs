using TaskBoard.Api.Shared;
using TaskBoard.Application.Tasks.CreateTask;
using TaskBoard.Application.Tasks.DeleteTask;
using TaskBoard.Application.Tasks.GetTask;
using TaskBoard.Application.Tasks.ListTasks;
using TaskBoard.Application.Tasks.UpdateTask;
using TaskBoard.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddApiDefaults();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("TaskBoard"));
builder.Services.AddScoped<CreateTaskHandler>();
builder.Services.AddScoped<ListTasksHandler>();
builder.Services.AddScoped<GetTaskHandler>();
builder.Services.AddScoped<UpdateTaskHandler>();
builder.Services.AddScoped<DeleteTaskHandler>();

var app = builder.Build();
app.MapApiDefaults();
await app.RunAsync();
