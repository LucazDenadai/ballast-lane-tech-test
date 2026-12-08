using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using NSubstitute;

using TaskBoard.Application.Common.Authentication;
using TaskBoard.Application.Tasks;
using TaskBoard.Domain.Tasks;
using TaskBoard.Domain.Users;
using TaskBoard.Infrastructure.Security;

namespace TaskBoard.Tasks.Api.Tests.Tasks;

/// <summary>
/// <c>POST /tasks</c> with real JWT validation. The token is issued exactly as the Users API issues it,
/// and the Tasks API accepts it without calling the Users API (#23).
/// </summary>
public sealed class CreateTaskEndpointTests : IDisposable
{
    private static readonly Uri TasksUri = new("/tasks", UriKind.Relative);

    private readonly User _john = User.Create("john@example.com", "John", "hash", DateTimeOffset.UnixEpoch);
    private readonly ITaskRepository _tasks = Substitute.For<ITaskRepository>();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public CreateTaskEndpointTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(_tasks)));
        _client = _factory.CreateClient();
        var token = new JwtTokenService(_factory.Services.GetRequiredService<IOptions<JwtOptions>>(), TimeProvider.System)
            .CreateAccessToken(_john).Token;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task PostTasks_WithATitleOnly_Returns201WithLocationAndAToDoTask()
    {
        using var response = await _client.PostAsJsonAsync(TasksUri, new { title = "Write the README" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var task = await response.Content.ReadFromJsonAsync<TaskView>();
        task.ShouldNotBeNull();
        task.Title.ShouldBe("Write the README");
        task.Status.ShouldBe("ToDo");
        task.DueDate.ShouldBeNull();
        response.Headers.Location.ShouldBe(new Uri($"/tasks/{task.Id}", UriKind.Relative));
    }

    [Fact]
    public async Task PostTasks_WithEveryField_ReturnsThemAll()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        using var response = await _client.PostAsJsonAsync(
            TasksUri, new { title = "Demo", description = "Prepare it", status = "InProgress", dueDate = today });

        var task = await response.Content.ReadFromJsonAsync<TaskView>();
        task.ShouldNotBeNull();
        task.ShouldBe(task with { Title = "Demo", Description = "Prepare it", Status = "InProgress", DueDate = today });
    }

    [Fact]
    public async Task PostTasks_WithAnOwnerIdInTheBody_StillMakesTheCallerTheOwner()
    {
        using var response = await _client.PostAsJsonAsync(TasksUri, new { title = "Mine", ownerId = Guid.CreateVersion7() });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        await _tasks.Received(1).AddAsync(Arg.Is<TaskItem>(task => task.OwnerId == _john.Id), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostTasks_WithInvalidFields_Returns400NamingEachField()
    {
        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

        using var response = await _client.PostAsJsonAsync(
            TasksUri, new { title = " ", description = new string('a', 2001), status = "Blocked", dueDate = yesterday });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem.ShouldNotBeNull();
        problem.Errors.Keys.ShouldBe(["title", "description", "status", "dueDate"], ignoreOrder: true);
        await _tasks.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task PostTasks_WithoutAToken_Returns401()
    {
        _client.DefaultRequestHeaders.Authorization = null;

        using var response = await _client.PostAsJsonAsync(TasksUri, new { title = "Title" });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
