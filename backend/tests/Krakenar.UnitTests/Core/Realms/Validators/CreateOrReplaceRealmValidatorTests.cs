using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;

namespace Krakenar.Core.Realms.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceRealmValidatorTests
{
  private readonly CreateOrReplaceRealmValidator _validator = new();

  [Fact(DisplayName = "It should accept a slug whose display name and description are white space.")]
  public void Given_SlugOnly_When_Validate_Then_Valid()
  {
    CreateOrReplaceRealmPayload payload = new("my-realm")
    {
      DisplayName = "   ",
      Description = ""
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a display name and a description.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    CreateOrReplaceRealmPayload payload = new("my-realm")
    {
      DisplayName = "My realm",
      Description = "A realm."
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject an invalid slug, display name and custom attribute.")]
  public void Given_InvalidProfile_When_Validate_Then_Errors()
  {
    CreateOrReplaceRealmPayload payload = new(" ")
    {
      DisplayName = new string('a', DisplayName.MaximumLength + 1),
      CustomAttributes = [new CustomAttributeDto("1key", "value")]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueSlug) && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.DisplayName) && error.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Key") && error.ErrorCode == "IdentifierValidator");
  }

  [Fact(DisplayName = "ValidateAndThrow: it should validate an invalid payload without throwing.")]
  public void Given_InvalidPayload_When_ValidateAndThrow_Then_NoException()
  {
    CreateOrReplaceRealmPayload payload = new(" ");

    _validator.ValidateAndThrow(payload);
    Assert.False(_validator.Validate(payload).IsValid);

    AbstractValidator<CreateOrReplaceRealmPayload> validator = _validator;
    Assert.Throws<ValidationException>(() => validator.ValidateAndThrow(payload));
  }
}
