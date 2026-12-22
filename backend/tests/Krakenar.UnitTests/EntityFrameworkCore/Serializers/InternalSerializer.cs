using System.Reflection;
using Krakenar.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Serializers;

internal static class InternalSerializer
{
  public static Type GetType(string typeName)
  {
    Type? type = typeof(KrakenarContext).Assembly.GetType($"Krakenar.EntityFrameworkCore.Serializers.{typeName}");
    return type ?? throw new InvalidOperationException($"{typeName} was not found.");
  }

  public static MethodInfo GetMethod(Type type, string name, params Type[] parameterTypes)
  {
    MethodInfo? method = type.GetMethod(name, BindingFlags.Public | BindingFlags.Static, parameterTypes);
    return method ?? throw new InvalidOperationException($"{type.Name}.{name} was not found.");
  }

  public static object? Invoke(MethodInfo method, params object?[] arguments)
  {
    try
    {
      return method.Invoke(null, arguments);
    }
    catch (TargetInvocationException exception) when (exception.InnerException is not null)
    {
      throw exception.InnerException;
    }
  }
}
