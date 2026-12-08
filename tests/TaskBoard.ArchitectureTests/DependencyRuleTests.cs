using System.Xml.Linq;

namespace TaskBoard.ArchitectureTests;

/// <summary>
/// The dependency rule of ADR-0002, checked against the project files: every compile-time
/// dependency of a project is declared there, including references the code does not use yet.
/// </summary>
public class DependencyRuleTests
{
    /// <summary>Each project and the exact TaskBoard projects it may reference (the ADR-0002 diagram).</summary>
    private static readonly Dictionary<string, string[]> AllowedProjectReferences = new()
    {
        ["TaskBoard.Domain"] = [],
        ["TaskBoard.Application"] = ["TaskBoard.Domain"],
        ["TaskBoard.Infrastructure"] = ["TaskBoard.Application"],
        ["TaskBoard.Api.Shared"] = ["TaskBoard.Application"],
        ["TaskBoard.Users.Api"] = ["TaskBoard.Api.Shared", "TaskBoard.Infrastructure"],
        ["TaskBoard.Tasks.Api"] = ["TaskBoard.Api.Shared", "TaskBoard.Infrastructure"],
        ["TaskBoard.Migrator"] = ["TaskBoard.Infrastructure"],
    };

    private static readonly string[] WebAndDataAccessPrefixes =
        ["Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Npgsql"];

    private static readonly string SourceDirectory = Path.Combine(FindRepositoryRoot(), "src");

    public static TheoryData<string> Projects => new(AllowedProjectReferences.Keys);

    public static TheoryData<string> CoreProjects => new("TaskBoard.Domain", "TaskBoard.Application");

    [Fact]
    public void EveryProjectUnderSrc_IsCoveredByTheRule()
    {
        // A project is a folder with a .csproj; leftover bin/obj folders from other branches are not.
        var projects = Directory.GetFiles(SourceDirectory, "*.csproj", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension);

        projects.ShouldBe(AllowedProjectReferences.Keys, ignoreOrder: true);
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void ProjectReferences_MatchTheArchitecture(string project)
    {
        var references = ItemsOf(project, "ProjectReference").Select(Path.GetFileNameWithoutExtension);

        references.ShouldBe(AllowedProjectReferences[project], ignoreOrder: true);
    }

    [Theory]
    [MemberData(nameof(CoreProjects))]
    public void CoreLayer_ReferencesNoWebOrDataAccessFramework(string project)
    {
        var dependencies = ItemsOf(project, "PackageReference").Concat(ItemsOf(project, "FrameworkReference"));

        dependencies.ShouldNotContain(
            dependency => WebAndDataAccessPrefixes.Any(prefix => dependency.StartsWith(prefix, StringComparison.Ordinal)));
    }

    private static IEnumerable<string> ItemsOf(string project, string itemType) =>
        XDocument.Load(Path.Combine(SourceDirectory, project, $"{project}.csproj"))
            .Descendants(itemType)
            .Select(item => (string?)item.Attribute("Include") ?? "");

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TaskBoard.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("TaskBoard.slnx not found above the test output directory.");
    }
}
