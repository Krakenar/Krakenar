using FluentValidation.Results;
using Krakenar.Contracts.Messages;

namespace Krakenar.Core.Messages.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class VariableValidatorTests
{
  private readonly VariableValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for a valid key/value pair at maximum key length.")]
  public void Given_ValidVariable_When_Validate_Then_Valid()
  {
    VariableDto variable = new(new string('a', Identifier.MaximumLength), "Ada");

    Assert.True(_validator.Validate(variable).IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when Key is empty, starts with a digit, or contains invalid characters.")]
  [InlineData("")]
  [InlineData("1name")]
  [InlineData("first-name")]
  public void Given_InvalidKey_When_Validate_Then_Invalid(string key)
  {
    ValidationResult result = _validator.Validate(new VariableDto(key, "value"));

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(VariableDto.Key));
  }

  [Theory(DisplayName = "Validate: it should fail when Value is empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyValue_When_Validate_Then_Invalid(string value)
  {
    ValidationResult result = _validator.Validate(new VariableDto("first_name", value));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(VariableDto.Value) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Key exceeds MaximumLength.")]
  public void Given_KeyOverMaximum_When_Validate_Then_Invalid()
  {
    VariableDto variable = new("a" + new string('b', Identifier.MaximumLength), "value");

    ValidationResult result = _validator.Validate(variable);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(VariableDto.Key) && e.ErrorCode == "MaximumLengthValidator");
  }
}
