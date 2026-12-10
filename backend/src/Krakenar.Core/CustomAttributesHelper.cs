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
