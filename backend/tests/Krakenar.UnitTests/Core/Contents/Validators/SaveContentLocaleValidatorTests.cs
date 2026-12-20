using FluentValidation.Results;
using Krakenar.Contracts.Contents;

namespace Krakenar.Core.Contents.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SaveContentLocaleValidatorTests
{
  private readonly SaveContentLocaleValidator _validator = new(new FakeUniqueNameSettings());

  [Fact(DisplayName = "It should accept a unique name whose display name and description are white space.")]
  public void Given_UniqueNameOnly_When_Validate_Then_Valid()
  {
    SaveContentLocalePayload payload = new("Home")
    {
      DisplayName = "   ",
      Description = ""
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a display name and a description.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    SaveContentLocalePayload payload = new("Home")
    {
      DisplayName = "Home Page",
      Description = "The home page."
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a unique name at the maximum length.")]
  public void Given_MaxUniqueName_When_Validate_Then_Valid()
  {
    SaveContentLocalePayload payload = new(new string('a', UniqueName.MaximumLength));

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a display name at the maximum length.")]
  public void Given_MaxDisplayName_When_Validate_Then_Valid()
  {
    SaveContentLocalePayload payload = new("Home")
    {
      DisplayName = new string('a', DisplayName.MaximumLength)
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject an empty unique name.")]
  public void Given_EmptyUniqueName_When_Validate_Then_Error()
  {
    SaveContentLocalePayload payload = new(" ");

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "It should reject an invalid unique name and display name.")]
  public void Given_InvalidProfile_When_Validate_Then_Errors()
  {
    SaveContentLocalePayload payload = new("home name!")
    {
      DisplayName = new string('a', DisplayName.MaximumLength + 1)
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "AllowedCharactersValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.DisplayName) && error.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "It should reject a unique name over the maximum length.")]
  public void Given_OverMaxUniqueName_When_Validate_Then_Error()
  {
    SaveContentLocalePayload payload = new(new string('a', UniqueName.MaximumLength + 1));

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "MaximumLengthValidator");
  }
}
