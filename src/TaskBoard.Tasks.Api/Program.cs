using TaskBoard.Api.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.AddApiDefaults();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapApiDefaults();

await app.RunAsync();
