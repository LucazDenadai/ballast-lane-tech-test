namespace TaskBoard.Migrator.Tests;

public class DependencyRuleTests
{
    private static readonly string[] ForbiddenPrefixes = ["Microsoft.AspNetCore", "TaskBoard.Api.Shared", "TaskBoard.Users.Api", "TaskBoard.Tasks.Api"];

    [Fact]
    public void Migrator_DoesNotUseTheWebLayer()
    {
        var references = typeof(Program).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        references.ShouldNotContain(name => ForbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }
}
