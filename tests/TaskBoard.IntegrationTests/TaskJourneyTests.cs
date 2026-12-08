using System.Net;
using System.Net.Http.Json;

using TaskBoard.Infrastructure.Persistence;
using TaskBoard.Infrastructure.Security;

namespace TaskBoard.IntegrationTests;

/// <summary>Sign-up, login and the task CRUD through both real APIs and the real database (ADR-0008, #109).</summary>
[Collection(StackFixture.Collection)]
public sealed class TaskJourneyTests(StackFixture stack) : IAsyncLifetime
{
    private static readonly Uri TasksUri = new("/tasks", UriKind.Relative);

    public Task InitializeAsync() => stack.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ANewUser_SignsUpLogsInAndManagesATask()
    {
        var (token, _) = await stack.SignUpAndLogInAsync("ana@example.com", "Ana");
        using var tasks = stack.CreateTasksClient(token);

        using var created = await tasks.PostAsJsonAsync(TasksUri, new { title = "Write the tests", status = "ToDo" });
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var task = (await created.Content.ReadFromJsonAsync<TaskBody>())!;
        created.Headers.Location!.ToString().ShouldEndWith($"/tasks/{task.Id}");

        (await tasks.GetFromJsonAsync<TaskBody[]>(TasksUri))!.ShouldHaveSingleItem().Title.ShouldBe("Write the tests");

        using var updated = await tasks.PutAsJsonAsync(ItemUri(task.Id), new { title = "Write the tests", status = "Done" });
        updated.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await tasks.GetFromJsonAsync<TaskBody>(ItemUri(task.Id)))!.Status.ShouldBe("Done");

        using var deleted = await tasks.DeleteAsync(ItemUri(task.Id));
        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var gone = await tasks.GetAsync(ItemUri(task.Id));
        gone.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AnotherUsersTask_IsNotFoundForReadUpdateAndDelete_AndStaysUnchanged()
    {
        var (johnToken, _) = await stack.SignUpAndLogInAsync("john@example.com", "John");
        var (maryToken, _) = await stack.SignUpAndLogInAsync("mary@example.com", "Mary");
        using var john = stack.CreateTasksClient(johnToken);
        using var mary = stack.CreateTasksClient(maryToken);
        using var created = await john.PostAsJsonAsync(TasksUri, new { title = "John's task", status = "ToDo" });
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var task = (await created.Content.ReadFromJsonAsync<TaskBody>())!;

        using var read = await mary.GetAsync(ItemUri(task.Id));
        using var update = await mary.PutAsJsonAsync(ItemUri(task.Id), new { title = "Taken", status = "Done" });
        using var delete = await mary.DeleteAsync(ItemUri(task.Id));

        read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        update.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        delete.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await mary.GetFromJsonAsync<TaskBody[]>(TasksUri))!.ShouldBeEmpty();
        var stillJohns = (await john.GetFromJsonAsync<TaskBody>(ItemUri(task.Id)))!;
        stillJohns.Title.ShouldBe("John's task");
        stillJohns.Status.ShouldBe("ToDo");
    }

    [Fact]
    public async Task TheSeededDemoCredentials_LogInAndSeeTheDemoBoard()
    {
        await using (var db = stack.CreateDbContext())
        {
            await DemoData.SeedAsync(db, new PasswordHasher(), TimeProvider.System, CancellationToken.None);
        }

        using var users = stack.CreateUsersClient();
        var (token, _) = await StackFixture.LogInAsync(users, DemoData.Email, DemoData.Password);
        using var tasks = stack.CreateTasksClient(token);

        var board = (await tasks.GetFromJsonAsync<TaskBody[]>(TasksUri))!;
        board.Select(task => task.Status).Distinct().ShouldBe(["ToDo", "InProgress", "Done"], ignoreOrder: true);
    }

    [Fact]
    public async Task TheTasksApi_RejectsATokenItDidNotIssue()
    {
        using var tasks = stack.CreateTasksClient("not-a-real-token");

        using var response = await tasks.GetAsync(TasksUri);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static Uri ItemUri(Guid id) => new($"/tasks/{id}", UriKind.Relative);

    private sealed record TaskBody(Guid Id, string Title, string? Description, string Status, DateOnly? DueDate);
}
