using Krakenar.Core;
using Krakenar.Core.Messages;

namespace Krakenar.EntityFrameworkCore.Serializers;

internal static class VariablesSerializer
{
  public static Dictionary<string, string> Deserialize(string? value)
  {
    return (value is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(value)) ?? [];
  }

  public static string? Serialize(IReadOnlyDictionary<Identifier, VariableValue> variables)
  {
    return variables.Count < 1 ? null : JsonSerializer.Serialize(variables.ToDictionary(variable => variable.Key.Value, variable => variable.Value.Value));
  }
}
