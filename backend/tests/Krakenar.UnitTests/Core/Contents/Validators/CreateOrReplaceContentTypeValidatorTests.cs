using FluentValidation.Results;
using Krakenar.Contracts.Contents;

namespace Krakenar.Core.Contents.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceContentTypeValidatorTests
{
  private readonly CreateOrReplaceContentTypeValidator _validator = new(new FakeUniqueNameSettings());

  [Fact(DisplayName = "It should accept a unique name whose display name and description are white space.")]
  public void Given_UniqueNameOnly_When_Validate_Then_Valid()
  {
    CreateOrReplaceContentTypePayload payload = new("Page")
    {
      DisplayName = "   ",
      Description = ""
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Theory(DisplayName = "It should accept both invariant and variant content types.")]
  [InlineData(true)]
  [InlineData(false)]
  public void Given_IsInvariant_When_Validate_Then_Valid(bool isInvariant)
  {
    CreateOrReplaceContentTypePayload payload = new("Page", isInvariant);

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a display name and a description.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    CreateOrReplaceContentTypePayload payload = new("Page", isInvariant: true)
    {
      DisplayName = "Web Page",
      Description = "A web page."
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject an invalid unique name and display name.")]
  public void Given_InvalidProfile_When_Validate_Then_Errors()
  {
    CreateOrReplaceContentTypePayload payload = new(" ")
    {
      DisplayName = new string('a', DisplayName.MaximumLength + 1)
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.DisplayName) && error.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "It should reject a unique name with forbidden characters.")]
  public void Given_ForbiddenCharacters_When_Validate_Then_Error()
  {
    CreateOrReplaceContentTypePayload payload = new("page name!");

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "AllowedCharactersValidator");
  }
}
