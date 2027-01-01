using Bogus;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class CustomAttributesHelperTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "AreEqual: it should return true when the dictionaries contain the same pairs.")]
  public void Given_SamePairs_When_AreEqual_Then_True()
  {
    Identifier firstKey = new(Key());
    Identifier secondKey = new(Key());
    CustomAttributeValue firstValue = new(_faker.Lorem.Sentence());
    CustomAttributeValue secondValue = new(_faker.Random.Int().ToString("D", CultureInfo.InvariantCulture));
    Dictionary<Identifier, CustomAttributeValue> left = new()
    {
      [firstKey] = firstValue,
      [secondKey] = secondValue
    };
    Dictionary<Identifier, CustomAttributeValue> right = new()
    {
      [secondKey] = secondValue,
      [firstKey] = firstValue
    };

    Assert.True(CustomAttributesHelper.AreEqual(left, right));
    Assert.True(CustomAttributesHelper.AreEqual(new Dictionary<Identifier, CustomAttributeValue>(), new Dictionary<Identifier, CustomAttributeValue>()));
  }

  [Fact(DisplayName = "AreEqual: it should return false when the dictionaries differ.")]
  public void Given_DifferentPairs_When_AreEqual_Then_False()
  {
    string key = Key();
    string otherKey = Key();
    string value = _faker.Lorem.Word();
    Dictionary<Identifier, CustomAttributeValue> left = new()
    {
      [new Identifier(key)] = new CustomAttributeValue(value)
    };

    Assert.False(CustomAttributesHelper.AreEqual(left, new Dictionary<Identifier, CustomAttributeValue>()));
    Assert.False(CustomAttributesHelper.AreEqual(left, new Dictionary<Identifier, CustomAttributeValue> { [new Identifier(otherKey)] = new CustomAttributeValue(value) }));
    Assert.False(CustomAttributesHelper.AreEqual(left, new Dictionary<Identifier, CustomAttributeValue> { [new Identifier(key)] = new CustomAttributeValue(value + "x") }));
    Assert.False(CustomAttributesHelper.AreEqual(left, new Dictionary<Identifier, CustomAttributeValue> { [new Identifier(key.ToUpperInvariant())] = new CustomAttributeValue(value) }));
  }

  [Fact(DisplayName = "ToDictionary: it should copy the custom attributes.")]
  public void Given_CustomAttributes_When_ToDictionary_Then_Copied()
  {
    KeyValuePair<string, string>[] customAttributes =
    [
      new(Key(), _faker.Commerce.Product()),
      new(Key(), _faker.Random.Bool().ToString())
    ];

    IReadOnlyDictionary<Identifier, CustomAttributeValue> dictionary = CustomAttributesHelper.ToDictionary(customAttributes);

    Assert.Equal(customAttributes.Length, dictionary.Count);
    foreach (KeyValuePair<string, string> customAttribute in customAttributes)
    {
      Assert.Equal(customAttribute.Value, dictionary[new Identifier(customAttribute.Key)].Value);
    }
  }

  [Fact(DisplayName = "ToDictionary: it should keep the last value when a key is duplicated.")]
  public void Given_DuplicateKey_When_ToDictionary_Then_LastValueKept()
  {
    string key = Key();
    string first = _faker.Lorem.Word();
    string last = first + "x";
    KeyValuePair<string, string>[] customAttributes =
    [
      new(key, first),
      new(key, last)
    ];

    IReadOnlyDictionary<Identifier, CustomAttributeValue> dictionary = CustomAttributesHelper.ToDictionary(customAttributes);

    Assert.Single(dictionary);
    Assert.Equal(last, dictionary[new Identifier(key)].Value);
  }

  [Fact(DisplayName = "ToDictionary: it should trim the key and the value.")]
  public void Given_PaddedText_When_ToDictionary_Then_Trimmed()
  {
    KeyValuePair<string, string> spaced = new("  key  ", "  value  ");

    IReadOnlyDictionary<Identifier, CustomAttributeValue> dictionary = CustomAttributesHelper.ToDictionary([spaced]);

    Assert.Equal("value", dictionary[new Identifier("key")].Value);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
