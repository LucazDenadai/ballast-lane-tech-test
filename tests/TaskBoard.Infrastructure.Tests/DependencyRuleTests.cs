namespace TaskBoard.Infrastructure.Tests;

public class DependencyRuleTests
{
    private static readonly string[] ForbiddenPrefixes = ["Microsoft.AspNetCore", "TaskBoard.Api.Shared", "TaskBoard.Users.Api", "TaskBoard.Tasks.Api", "TaskBoard.Migrator"];

    [Fact]
    public void Infrastructure_DoesNotUseTheWebLayer()
    {
        var references = InfrastructureAssembly.Reference.GetReferencedAssemblies().Select(a => a.Name!);

        references.ShouldNotContain(name => ForbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }
}
