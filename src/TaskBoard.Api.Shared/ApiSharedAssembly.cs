using System.Reflection;

namespace TaskBoard.Api.Shared;

/// <summary>Handle to this assembly, used by the dependency rule tests.</summary>
public static class ApiSharedAssembly
{
    public static Assembly Reference => typeof(ApiSharedAssembly).Assembly;
}
