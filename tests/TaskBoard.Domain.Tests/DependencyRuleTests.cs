namespace TaskBoard.Domain.Tests;

public class DependencyRuleTests
{
    [Fact]
    public void Domain_UsesOnlyTheBaseClassLibrary()
    {
        var references = DomainAssembly.Reference.GetReferencedAssemblies().Select(a => a.Name!);

        references.ShouldAllBe(name => name == "netstandard" || name.StartsWith("System", StringComparison.Ordinal));
    }
}
