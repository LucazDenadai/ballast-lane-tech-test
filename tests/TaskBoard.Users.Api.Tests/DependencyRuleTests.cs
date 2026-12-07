namespace TaskBoard.Users.Api.Tests;

public class DependencyRuleTests
{
    private static readonly string[] ForbiddenPrefixes = ["TaskBoard.Tasks.Api", "TaskBoard.Migrator"];

    [Fact]
    public void UsersApi_DoesNotDependOnTheTasksApi()
    {
        var references = typeof(Program).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        references.ShouldNotContain(name => ForbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }
}
