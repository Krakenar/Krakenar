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
  } // TODO(fpion): remove this
  public static bool AreEqual(IReadOnlyDictionary<Identifier, CustomAttributeValue> left, IReadOnlyDictionary<Identifier, CustomAttributeValue> right)
  {
    if (left.Count != right.Count)
    {
      return false;
    }
    foreach (Identifier key in left.Keys)
    {
      if (!right.TryGetValue(key, out CustomAttributeValue? value) || !left[key].Equals(value))
      {
        return false;
      }
    }
    return true;
  }

  public static IReadOnlyDictionary<string, string> Decode(string? value)
  {
    return ((value is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(value)) ?? []).AsReadOnly();
  } // TODO(fpion): remove this

  public static string? Encode(IReadOnlyDictionary<string, string> customAttributes)
  {
    return customAttributes.Count == 0 ? null : JsonSerializer.Serialize(customAttributes);
  } // TODO(fpion): remove this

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
