namespace TaskBoard.Application.Tests;

public class DependencyRuleTests
{
    private static readonly string[] ForbiddenPrefixes = ["Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Npgsql", "TaskBoard.Infrastructure", "TaskBoard.Api.Shared"];

    [Fact]
    public void Application_DoesNotUseWebOrDataAccessFrameworks()
    {
        var references = ApplicationAssembly.Reference.GetReferencedAssemblies().Select(a => a.Name!);

        references.ShouldNotContain(name => ForbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }
}
