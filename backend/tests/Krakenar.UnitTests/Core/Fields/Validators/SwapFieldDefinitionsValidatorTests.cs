using FluentValidation.Results;
using Krakenar.Contracts.Fields;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SwapFieldDefinitionsValidatorTests
{
  private readonly SwapFieldDefinitionsValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for two different non-empty field identifiers.")]
  public void Given_TwoDifferentFields_When_Validate_Then_Valid()
  {
    SwapFieldDefinitionsPayload payload = new("Title", "Body");

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when First is empty.")]
  public void Given_EmptyFirst_When_Validate_Then_Invalid()
  {
    SwapFieldDefinitionsPayload payload = new(string.Empty, "Body");

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SwapFieldDefinitionsPayload.First) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Second is empty.")]
  public void Given_EmptySecond_When_Validate_Then_Invalid()
  {
    SwapFieldDefinitionsPayload payload = new("Title", string.Empty);

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SwapFieldDefinitionsPayload.Second) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when First and Second are equal.")]
  public void Given_SameFields_When_Validate_Then_Invalid()
  {
    SwapFieldDefinitionsPayload payload = new("Title", "Title");

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SwapFieldDefinitionsPayload.Second) && e.ErrorCode == "NotEqualValidator");
  }
}
