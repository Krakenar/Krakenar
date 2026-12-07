using Bogus;
using Krakenar.Contracts;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class CustomAttributesHelperTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "AreEqual: it should return true when the dictionaries contain the same pairs.")]
  public void Given_SamePairs_When_AreEqual_Then_True()
  {
    string firstKey = Key();
    string secondKey = Key();
    string firstValue = _faker.Lorem.Sentence();
    string secondValue = _faker.Random.Int().ToString();
    Dictionary<string, string> left = new()
    {
      [firstKey] = firstValue,
      [secondKey] = secondValue
    };
    Dictionary<string, string> right = new()
    {
      [secondKey] = secondValue,
      [firstKey] = firstValue
    };

    Assert.True(CustomAttributesHelper.AreEqual(left, right));
    Assert.True(CustomAttributesHelper.AreEqual(new Dictionary<string, string>(), new Dictionary<string, string>()));
  }

  [Fact(DisplayName = "AreEqual: it should return false when the dictionaries differ.")]
  public void Given_DifferentPairs_When_AreEqual_Then_False()
  {
    string key = Key();
    string otherKey = Key();
    string value = _faker.Lorem.Word();
    Dictionary<string, string> left = new()
    {
      [key] = value
    };

    Assert.False(CustomAttributesHelper.AreEqual(left, new Dictionary<string, string>()));
    Assert.False(CustomAttributesHelper.AreEqual(left, new Dictionary<string, string> { [otherKey] = value }));
    Assert.False(CustomAttributesHelper.AreEqual(left, new Dictionary<string, string> { [key] = value + "x" }));
    Assert.False(CustomAttributesHelper.AreEqual(left, new Dictionary<string, string> { [key.ToUpperInvariant()] = value }));
  }

  [Theory(DisplayName = "Decode: it should return an empty dictionary when the value is null, JSON null or empty.")]
  [InlineData(null)]
  [InlineData("null")]
  [InlineData("{}")]
  public void Given_EmptyValue_When_Decode_Then_Empty(string? value)
  {
    IReadOnlyDictionary<string, string> decoded = CustomAttributesHelper.Decode(value);

    Assert.Empty(decoded);
  }

  [Fact(DisplayName = "Encode: it should round-trip a dictionary and omit an empty one.")]
  public void Given_Dictionary_When_Encode_Then_RoundTrip()
  {
    Dictionary<string, string> customAttributes = new()
    {
      [Key()] = _faker.Lorem.Sentence(),
      [Key()] = _faker.Random.AlphaNumeric(12)
    };

    string? encoded = CustomAttributesHelper.Encode(customAttributes);
    Assert.False(string.IsNullOrWhiteSpace(encoded));
    Assert.True(CustomAttributesHelper.AreEqual(customAttributes, CustomAttributesHelper.Decode(encoded)));
    Assert.Null(CustomAttributesHelper.Encode(new Dictionary<string, string>()));
  }

  [Fact(DisplayName = "ToDictionary: it should copy the custom attributes.")]
  public void Given_CustomAttributes_When_ToDictionary_Then_Copied()
  {
    CustomAttributeDto[] customAttributes =
    [
      new(Key(), _faker.Commerce.Product()),
      new(Key(), _faker.Random.Bool().ToString())
    ];

    IReadOnlyDictionary<string, string> dictionary = CustomAttributesHelper.ToDictionary(customAttributes.ToValueObjects());

    Assert.Equal(customAttributes.Length, dictionary.Count);
    foreach (CustomAttributeDto customAttribute in customAttributes)
    {
      Assert.Equal(customAttribute.Value, dictionary[customAttribute.Key]);
    }
  }

  [Fact(DisplayName = "ToDictionary: it should keep the last value when a key is duplicated.")]
  public void Given_DuplicateKey_When_ToDictionary_Then_LastValueKept()
  {
    string key = Key();
    string first = _faker.Lorem.Word();
    string last = first + "x";
    CustomAttributeDto[] customAttributes =
    [
      new(key, first),
      new(key, last)
    ];

    IReadOnlyDictionary<string, string> dictionary = CustomAttributesHelper.ToDictionary(customAttributes.ToValueObjects());

    Assert.Single(dictionary);
    Assert.Equal(last, dictionary[key]);
  }

  [Theory(DisplayName = "Decode: it should throw JsonException when the JSON is not an object.")]
  [InlineData("")]
  [InlineData("{")]
  [InlineData("[]")]
  [InlineData("\"text\"")]
  public void Given_InvalidJson_When_Decode_Then_JsonException(string value)
  {
    Assert.Throws<JsonException>(() => CustomAttributesHelper.Decode(value));
  }

  [Fact(DisplayName = "ToDictionary: it should trim the key and the value.")]
  public void Given_PaddedText_When_ToDictionary_Then_Trimmed()
  {
    CustomAttributeDto spaced = new("  key  ", "  value  ");

    IReadOnlyDictionary<string, string> dictionary = CustomAttributesHelper.ToDictionary([spaced.ToValueObject()]);

    Assert.Equal("value", dictionary["key"]);
  }

  [Theory(DisplayName = "ToValueObject: it should reject an empty value.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyValue_When_ToValueObject_Then_ValidationException(string? value)
  {
    CustomAttributeDto customAttribute = new("key", value!);

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => customAttribute.ToValueObject());

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator");
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
