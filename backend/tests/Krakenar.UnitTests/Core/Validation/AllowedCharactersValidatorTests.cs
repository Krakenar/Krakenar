using Bogus;
using FluentValidation;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class AllowedCharactersValidatorTests
{
  private readonly Faker _faker = new();
  private readonly ValidationContext<AllowedCharactersValidatorTests> _context;
  private readonly AllowedCharactersValidator<AllowedCharactersValidatorTests> _validator = new("0123456789");

  public AllowedCharactersValidatorTests()
  {
    _context = new ValidationContext<AllowedCharactersValidatorTests>(this);
  }

  [Fact(DisplayName = "GetDefaultMessageTemplate: it should return the correct default message template.")]
  public void Given_Validator_When_GetDefaultMessageTemplate_Then_CorrectMessage()
  {
    string expected = $"'{{PropertyName}}' may only include the following characters: {_validator.AllowedCharacters}";
    Assert.Equal(expected, _validator.GetDefaultMessageTemplate(errorCode: string.Empty));
  }

  [Fact(DisplayName = "IsValid: it should return false when there are characters that are not allowed.")]
  public void Given_CharactersNotAllowed_When_IsValid_Then_FalseReturned()
  {
    Assert.False(_validator.IsValid(_context, _faker.Random.String2(6, "abcdefghijklmnopqrstuvwxyz")));
  }

  [Fact(DisplayName = "IsValid: it should return true when the allowed characters are null.")]
  public void Given_NullAllowedCharacters_When_IsValid_Then_TrueReturned()
  {
    AllowedCharactersValidator<AllowedCharactersValidatorTests> validator = new(allowedCharacters: null);
    Assert.True(validator.IsValid(_context, _faker.Internet.Password()));
  }

  [Fact(DisplayName = "IsValid: it should return true when all characters are allowed.")]
  public void Given_OnlyAllowedCharacters_When_IsValid_Then_TrueReturned()
  {
    string value = _faker.Random.String2(6, "0123456789");
    Assert.True(_validator.IsValid(_context, value));
  }

  [Fact(DisplayName = "IsValid: it should reject characters when the allowed set is empty.")]
  public void Given_EmptyAllowedCharacters_When_IsValid_Then_OnlyEmptyValueAccepted()
  {
    AllowedCharactersValidator<AllowedCharactersValidatorTests> validator = new(string.Empty);

    Assert.True(validator.IsValid(_context, string.Empty));
    Assert.False(validator.IsValid(_context, "a"));
  }

  [Fact(DisplayName = "IsValid: it should accept an empty value and a single allowed character.")]
  public void Given_EmptyOrSingleCharacter_When_IsValid_Then_Expected()
  {
    Assert.True(_validator.IsValid(_context, string.Empty));
    Assert.True(_validator.IsValid(_context, "0"));
    Assert.False(_validator.IsValid(_context, "0a"));
  }

  [Fact(DisplayName = "IsValid: it should accept a null value when every character is allowed.")]
  public void Given_NullValueAndNullAllowedCharacters_When_IsValid_Then_TrueReturned()
  {
    AllowedCharactersValidator<AllowedCharactersValidatorTests> validator = new(allowedCharacters: null);

    Assert.True(validator.IsValid(_context, null!));
  }
}
