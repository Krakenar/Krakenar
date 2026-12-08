using Krakenar.Contracts;

namespace Krakenar.Core;

public static class CustomAttributesHelper
{
  public static bool AreEqual(IReadOnlyDictionary<string, string> left, IReadOnlyDictionary<string, string> right)
  {
    if (left.Count != right.Count)
    {
      return false;
    }
    foreach (string key in left.Keys)
    {
      if (!right.TryGetValue(key, out string? value) || left[key] != value)
      {
        return false;
      }
    }
    return true;
  }

  public static IReadOnlyDictionary<string, string> Decode(string? value)
  {
    return ((value is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(value)) ?? []).AsReadOnly();
  }

  public static string? Encode(IReadOnlyDictionary<string, string> customAttributes)
  {
    return customAttributes.Count == 0 ? null : JsonSerializer.Serialize(customAttributes);
  }

  public static IReadOnlyDictionary<string, string> Merge(IReadOnlyDictionary<string, string> old, IReadOnlyDictionary<string, string> @new)
  {
    Dictionary<string, string> customAttributes = new(capacity: old.Count + @new.Count);
    foreach (KeyValuePair<string, string> customAttribute in old)
    {
      customAttributes[customAttribute.Key] = customAttribute.Value;
    }
    foreach (KeyValuePair<string, string> customAttribute in @new)
    {
      customAttributes[customAttribute.Key] = customAttribute.Value;
    }
    return customAttributes.AsReadOnly();
  }

  public static IReadOnlyDictionary<string, string> ToDictionary(IEnumerable<CustomAttribute>? customAttributes)
  {
    if (customAttributes is null)
    {
      return new Dictionary<string, string>().AsReadOnly();
    }
    Dictionary<string, string> result = new(capacity: customAttributes.Count());
    foreach (CustomAttribute customAttribute in customAttributes)
    {
      result[customAttribute.Key.Value] = customAttribute.Value;
    }
    return result.AsReadOnly();
  }

  public static CustomAttribute ToValueObject(this CustomAttributeDto customAttribute) => new(new Identifier(customAttribute.Key), customAttribute.Value);
  public static IEnumerable<CustomAttribute> ToValueObjects(this IEnumerable<CustomAttributeDto> customAttributes) => customAttributes.Select(ToValueObject);
}
