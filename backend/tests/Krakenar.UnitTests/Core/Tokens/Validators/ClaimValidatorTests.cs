using FluentValidation.Results;
using Krakenar.Contracts.Tokens;

namespace Krakenar.Core.Tokens.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class ClaimValidatorTests
{
  private readonly ClaimValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for a valid claim.")]
  public void Given_ValidClaim_When_Validate_Then_Valid()
  {
    ClaimDto claim = new("role", "admin", ClaimValueTypes.String);

    ValidationResult result = _validator.Validate(claim);

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when Name is empty or not a valid identifier.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("123invalid")]
  [InlineData("bad-name")]
  [InlineData("bad name")]
  public void Given_InvalidName_When_Validate_Then_Invalid(string name)
  {
    ClaimDto claim = new(name, "value");

    ValidationResult result = _validator.Validate(claim);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ClaimDto.Name));
  }

  [Theory(DisplayName = "Validate: it should fail when Value is empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyValue_When_Validate_Then_Invalid(string value)
  {
    ClaimDto claim = new("role", value);

    ValidationResult result = _validator.Validate(claim);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ClaimDto.Value));
  }

  [Fact(DisplayName = "Validate: it should enforce Identifier.MaximumLength boundary on Name.")]
  public void Given_NameAtAndOverMaxLength_When_Validate_Then_BoundaryEnforced()
  {
    ClaimDto atMax = new(new string('a', Identifier.MaximumLength), "value");
    ClaimDto overMax = new(new string('a', Identifier.MaximumLength + 1), "value");

    Assert.True(_validator.Validate(atMax).IsValid);

    ValidationResult overResult = _validator.Validate(overMax);
    Assert.False(overResult.IsValid);
    Assert.Contains(overResult.Errors, e => e.PropertyName == nameof(ClaimDto.Name) && e.ErrorCode == "MaximumLengthValidator");
  }
}
