using Krakenar.Core;

namespace Krakenar.EntityFrameworkCore.Serializers;

internal static class CustomAttributesSerializer
{
  public static Dictionary<string, string> Deserialize(string? value)
  {
    return (value is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(value)) ?? [];
  }

  public static string? Serialize(IReadOnlyDictionary<Identifier, CustomAttributeValue> customAttributes)
  {
    return Serialize(customAttributes.ToDictionary(customAttribute => customAttribute.Key.Value, customAttribute => customAttribute.Value.Value));
  }
  public static string? Serialize(IReadOnlyDictionary<string, string> customAttributes)
  {
    return customAttributes.Count < 1 ? null : JsonSerializer.Serialize(customAttributes);
  }
}
