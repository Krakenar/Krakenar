using Bogus;
using ValidationResult = FluentValidation.Results.ValidationResult;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class CustomAttributeValidatorTests
{
  private readonly Faker _faker = new();
  private readonly CustomAttributeValidator _validator = new();

  [Fact(DisplayName = "It should accept a custom attribute with an identifier key and a value.")]
  public void Given_CustomAttribute_When_Validate_Then_Valid()
  {
    KeyValuePair<string, string> customAttribute = new(Key(length: 12), _faker.Commerce.Product());

    Assert.True(_validator.Validate(customAttribute).IsValid);
  }

  [Fact(DisplayName = "It should accept an identifier key at the maximum length.")]
  public void Given_MaximumKeyLength_When_Validate_Then_Valid()
  {
    KeyValuePair<string, string> customAttribute = new(Key(length: byte.MaxValue), _faker.Random.Word());

    Assert.True(_validator.Validate(customAttribute).IsValid);
  }

  [Fact(DisplayName = "It should reject an empty key, an invalid key, an empty value and a key that is too long.")]
  public void Given_InvalidCustomAttribute_When_Validate_Then_Invalid()
  {
    AssertError(new KeyValuePair<string, string>(string.Empty, _faker.Random.Word()), "NotEmptyValidator", "Key");
    AssertError(new KeyValuePair<string, string>("123_invalid", _faker.Random.Word()), "IdentifierValidator", "Key");
    AssertError(new KeyValuePair<string, string>("key-name", _faker.Random.Word()), "IdentifierValidator", "Key");
    AssertError(new KeyValuePair<string, string>(Key(length: byte.MaxValue + 1), _faker.Random.Word()), "MaximumLengthValidator", "Key");
    AssertError(new KeyValuePair<string, string>(Key(length: 8), "   "), "NotEmptyValidator", "Value");
  }

  [Fact(DisplayName = "It should accept an underscore key and a long value.")]
  public void Given_UnderscoreKeyAndLongValue_When_Validate_Then_Valid()
  {
    KeyValuePair<string, string> customAttribute = new("_", new string('v', 1000));

    Assert.True(_validator.Validate(customAttribute).IsValid);
  }

  [Fact(DisplayName = "It should reject a null key.")]
  public void Given_NullKey_When_Validate_Then_NotEmptyValidator()
  {
    AssertError(new KeyValuePair<string, string>(null!, _faker.Random.Word()), "NotEmptyValidator", "Key");
  }

  [Fact(DisplayName = "It should reject a null value.")]
  public void Given_NullValue_When_Validate_Then_NotEmptyValidator()
  {
    AssertError(new KeyValuePair<string, string>(Key(length: 8), null!), "NotEmptyValidator", "Value");
  }

  private void AssertError(KeyValuePair<string, string> customAttribute, string errorCode, string propertyName)
  {
    ValidationResult result = _validator.Validate(customAttribute);
    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, error => error.ErrorCode == errorCode && error.PropertyName == propertyName);
  }

  private string Key(int length) => _faker.Random.String2(length, "abcdefghijklmnopqrstuvwxyz");
}
