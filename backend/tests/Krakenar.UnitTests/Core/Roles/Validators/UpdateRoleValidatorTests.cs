using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;

namespace Krakenar.Core.Roles.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateRoleValidatorTests
{
  private readonly UpdateRoleValidator _validator = new(new FakeUniqueNameSettings());

  [Fact(DisplayName = "It should accept a payload whose optional fields are absent or white space.")]
  public void Given_EmptyPayload_When_Validate_Then_Valid()
  {
    UpdateRolePayload payload = new()
    {
      UniqueName = "   ",
      DisplayName = new Optional<string>(null),
      Description = new Optional<string>("   ")
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a present display name and description.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    UpdateRolePayload payload = new()
    {
      UniqueName = "admin",
      DisplayName = new Optional<string>("Editors"),
      Description = new Optional<string>("People who edit."),
      CustomAttributes = [new CustomAttributeDto("team", "core")]
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject a present value that breaks the same rules as create or replace.")]
  public void Given_InvalidProfile_When_Validate_Then_Errors()
  {
    UpdateRolePayload payload = new()
    {
      UniqueName = "admin user",
      DisplayName = new Optional<string>(new string('a', DisplayName.MaximumLength + 1)),
      CustomAttributes = [new CustomAttributeDto("1key", "value")]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "AllowedCharactersValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.DisplayName)) && error.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Key") && error.ErrorCode == "IdentifierValidator");
  }
}
