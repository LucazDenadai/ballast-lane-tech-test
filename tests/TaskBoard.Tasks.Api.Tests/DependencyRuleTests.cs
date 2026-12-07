namespace TaskBoard.Tasks.Api.Tests;

public class DependencyRuleTests
{
    private static readonly string[] ForbiddenPrefixes = ["TaskBoard.Users.Api", "TaskBoard.Migrator"];

    [Fact]
    public void TasksApi_DoesNotDependOnTheUsersApi()
    {
        var references = typeof(Program).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        references.ShouldNotContain(name => ForbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }
}
