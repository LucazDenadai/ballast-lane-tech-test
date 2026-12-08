using TaskBoard.Api.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.AddApiDefaults();

var app = builder.Build();

app.MapApiDefaults();

await app.RunAsync();
