using System.Reflection;

namespace TaskBoard.Domain;

/// <summary>Handle to this assembly, used by the dependency rule tests.</summary>
public static class DomainAssembly
{
    public static Assembly Reference => typeof(DomainAssembly).Assembly;
}
