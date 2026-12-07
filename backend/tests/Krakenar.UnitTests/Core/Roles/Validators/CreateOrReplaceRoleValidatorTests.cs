using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;

namespace Krakenar.Core.Roles.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceRoleValidatorTests
{
  private readonly CreateOrReplaceRoleValidator _validator = new(new FakeUniqueNameSettings());

  [Fact(DisplayName = "It should accept a unique name whose display name and description are white space.")]
  public void Given_UniqueNameOnly_When_Validate_Then_Valid()
  {
    CreateOrReplaceRolePayload payload = new("admin")
    {
      DisplayName = "   ",
      Description = ""
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a display name, a description and a custom attribute.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    CreateOrReplaceRolePayload payload = new("admin")
    {
      DisplayName = "Editors",
      Description = "People who edit.",
      CustomAttributes = [new CustomAttributeDto("team", "core")]
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject an invalid unique name, display name and custom attribute.")]
  public void Given_InvalidProfile_When_Validate_Then_Errors()
  {
    CreateOrReplaceRolePayload payload = new(" ")
    {
      DisplayName = new string('a', DisplayName.MaximumLength + 1),
      CustomAttributes = [new CustomAttributeDto("key", "   ")]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.DisplayName) && error.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Value") && error.ErrorCode == "NotEmptyValidator");
  }
}
