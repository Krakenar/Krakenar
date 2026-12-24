using Krakenar.Core.Fields;

namespace Krakenar.EntityFrameworkCore.Serializers;

internal static class FieldValuesSerializer
{
  public static Dictionary<Guid, string> Deserialize(string? value)
  {
    return (value is null ? null : JsonSerializer.Deserialize<Dictionary<Guid, string>>(value)) ?? [];
  }

  public static string? Serialize(IReadOnlyDictionary<Guid, FieldValue> fieldValues)
  {
    return fieldValues.Count < 1 ? null : JsonSerializer.Serialize(fieldValues.ToDictionary(field => field.Key, field => field.Value.Value));
  }
}
