using System.Net.Http.Headers;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using NSubstitute;

using TaskBoard.Application.Common.Authentication;
using TaskBoard.Application.Tasks;
using TaskBoard.Domain.Users;
using TaskBoard.Infrastructure.Security;

namespace TaskBoard.Tasks.Api.Tests;

/// <summary>
/// The Tasks API in memory with a fake task repository, plus clients authenticated exactly as the Users API
/// would authenticate them (ADR-0006). The Tasks API never calls the Users API to accept the token.
/// </summary>
public sealed class TasksApiFactory : WebApplicationFactory<Program>
{
    public ITaskRepository Tasks { get; } = Substitute.For<ITaskRepository>();

    public HttpClient CreateClientFor(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var client = CreateClient();
        var token = new JwtTokenService(Services.GetRequiredService<IOptions<JwtOptions>>(), TimeProvider.System)
            .CreateAccessToken(user).Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
        builder.ConfigureTestServices(services => services.AddSingleton(Tasks));
}
