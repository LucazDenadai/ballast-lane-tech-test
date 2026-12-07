namespace TaskBoard.Api.Shared.Tests;

public class DependencyRuleTests
{
    private static readonly string[] ForbiddenPrefixes = ["TaskBoard.Infrastructure", "Microsoft.EntityFrameworkCore", "Npgsql"];

    [Fact]
    public void ApiShared_DoesNotUseInfrastructureOrDataAccess()
    {
        var references = ApiSharedAssembly.Reference.GetReferencedAssemblies().Select(a => a.Name!);

        references.ShouldNotContain(name => ForbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }
}
