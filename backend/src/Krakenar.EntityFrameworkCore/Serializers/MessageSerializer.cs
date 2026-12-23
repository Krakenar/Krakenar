using Krakenar.Core;
using Krakenar.Core.Messages;

namespace Krakenar.EntityFrameworkCore.Serializers;

internal static class MessageSerializer
{
  public static Dictionary<string, string> DeserializeResultData(string? value)
  {
    return (value is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(value)) ?? [];
  }

  public static Dictionary<string, string> DeserializeVariables(string? value)
  {
    return (value is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(value)) ?? [];
  }

  public static string? SerializeResultData(IReadOnlyDictionary<string, string>? resultData)
  {
    if (resultData is null || resultData.Count < 1)
    {
      return null;
    }

    return JsonSerializer.Serialize(resultData.ToDictionary(variable => variable.Key, variable => variable.Value));
  }

  public static string? SerializeVariables(IReadOnlyDictionary<Identifier, VariableValue> variables)
  {
    return variables.Count < 1 ? null : JsonSerializer.Serialize(variables.ToDictionary(variable => variable.Key.Value, variable => variable.Value.Value));
  }
}
