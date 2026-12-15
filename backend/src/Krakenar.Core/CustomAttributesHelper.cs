using Krakenar.Contracts;

namespace Krakenar.Core;

public static class CustomAttributesHelper
{
  public static bool AreEqual(IReadOnlyDictionary<Identifier, CustomAttributeValue> left, IReadOnlyDictionary<Identifier, CustomAttributeValue> right)
  {
    if (left.Count != right.Count)
    {
      return false;
    }
    foreach (Identifier key in left.Keys)
    {
      if (!right.TryGetValue(key, out CustomAttributeValue? value) || !Equals(left[key], value))
      {
        return false;
      }
    }
    return true;
  }

  public static IReadOnlyDictionary<string, string> Deserialize(string? value)
  {
    Dictionary<string, string> customAttributes = (value is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(value)) ?? [];
    return customAttributes.AsReadOnly();
  }

  public static string? Serialize(IReadOnlyDictionary<Identifier, CustomAttributeValue> customAttributes)
  {
    return Serialize(customAttributes.ToDictionary(customAttribute => customAttribute.Key.Value, customAttribute => customAttribute.Value.Value));
  }
  public static string? Serialize(IReadOnlyDictionary<string, string> customAttributes)
  {
    return customAttributes.Count < 1 ? null : JsonSerializer.Serialize(customAttributes);
  }

  public static IEnumerable<CustomAttributeDto> ToCustomAttributes(string? value)
  {
    return ToCustomAttributes(Deserialize(value));
  }
  public static IEnumerable<CustomAttributeDto> ToCustomAttributes(IReadOnlyDictionary<string, string> customAttributes)
  {
    return customAttributes.Select(customAttribute => new CustomAttributeDto(customAttribute));
  }

  public static IReadOnlyDictionary<Identifier, CustomAttributeValue> ToDictionary(IEnumerable<CustomAttributeDto> customAttributes)
  {
    Dictionary<Identifier, CustomAttributeValue> attributes = new(capacity: customAttributes.Count());
    foreach (CustomAttributeDto customAttribute in customAttributes)
    {
      Identifier key = new(customAttribute.Key);
      CustomAttributeValue value = new(customAttribute.Value);
      attributes[key] = value;
    }
    return attributes.AsReadOnly();
  }
}
