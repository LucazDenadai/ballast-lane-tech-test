using System.Reflection;

namespace TaskBoard.Application;

/// <summary>Handle to this assembly, used by the dependency rule tests.</summary>
public static class ApplicationAssembly
{
    public static Assembly Reference => typeof(ApplicationAssembly).Assembly;
}
