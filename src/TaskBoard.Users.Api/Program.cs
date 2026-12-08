using TaskBoard.Api.Shared;
using TaskBoard.Application.Users.GetCurrentUser;
using TaskBoard.Application.Users.Login;
using TaskBoard.Application.Users.Sessions;
using TaskBoard.Application.Users.SignUp;
using TaskBoard.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddApiDefaults(allowCredentials: true);
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("TaskBoard"));
builder.Services.AddScoped<SignUpHandler>();
builder.Services.AddScoped<GetCurrentUserHandler>();
builder.Services.AddScoped<LoginHandler>();
builder.Services.AddSingleton<SessionIssuer>();
builder.Services.AddScoped<RefreshSessionHandler>();
builder.Services.AddScoped<LogoutHandler>();

var app = builder.Build();
app.MapApiDefaults();
await app.RunAsync();
