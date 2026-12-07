using System.Reflection;

namespace TaskBoard.Infrastructure;

/// <summary>Handle to this assembly, used by the dependency rule tests.</summary>
public static class InfrastructureAssembly
{
    public static Assembly Reference => typeof(InfrastructureAssembly).Assembly;
}
