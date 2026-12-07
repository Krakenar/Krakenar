using Bogus;
using FluentValidation;
using Krakenar.Contracts;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class CustomAttributesValidatorTests
{
  private readonly Faker _faker = new();
  private readonly ValidationContext<CustomAttributesValidatorTests> _context;
  private readonly CustomAttributesValidator<CustomAttributesValidatorTests> _validator = new();

  public CustomAttributesValidatorTests()
  {
    _context = new ValidationContext<CustomAttributesValidatorTests>(this);
  }

  [Fact(DisplayName = "GetDefaultMessageTemplate: it should return the correct default message template.")]
  public void Given_Validator_When_GetDefaultMessageTemplate_Then_CorrectMessage()
  {
    Assert.Equal(
      "'{PropertyName}' may only contain unique custom attribute keys.",
      _validator.GetDefaultMessageTemplate(errorCode: string.Empty));
  }

  [Fact(DisplayName = "IsValid: it should return true when every key is unique.")]
  public void Given_UniqueKeys_When_IsValid_Then_True()
  {
    CustomAttributeDto[] customAttributes =
    [
      new(Key(), _faker.Lorem.Word()),
      new(Key(), _faker.Lorem.Word())
    ];

    Assert.True(_validator.IsValid(_context, customAttributes));
    Assert.True(_validator.IsValid(_context, []));
  }

  [Fact(DisplayName = "IsValid: it should return false when a key is duplicated.")]
  public void Given_DuplicateKey_When_IsValid_Then_False()
  {
    string key = Key();
    CustomAttributeDto[] customAttributes =
    [
      new(key, _faker.Lorem.Word()),
      new(Key(), _faker.Lorem.Word()),
      new(key, _faker.Lorem.Word())
    ];

    Assert.False(_validator.IsValid(_context, customAttributes));
  }

  [Fact(DisplayName = "IsValid: it should compare keys with case sensitivity.")]
  public void Given_DifferentCase_When_IsValid_Then_True()
  {
    CustomAttributeDto[] customAttributes =
    [
      new("Key", _faker.Lorem.Word()),
      new("key", _faker.Lorem.Word()),
      new("key ", _faker.Lorem.Word())
    ];

    Assert.True(_validator.IsValid(_context, customAttributes));
  }

  [Fact(DisplayName = "IsValid: it should reject duplicated empty keys.")]
  public void Given_EmptyKeys_When_IsValid_Then_False()
  {
    CustomAttributeDto[] customAttributes =
    [
      new(string.Empty, _faker.Lorem.Word()),
      new(string.Empty, _faker.Lorem.Word())
    ];

    Assert.False(_validator.IsValid(_context, customAttributes));
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
