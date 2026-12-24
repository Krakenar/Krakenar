using FluentValidation.Results;
using Krakenar.Contracts.Contents;

namespace Krakenar.Core.Contents.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceContentValidatorTests
{
  private readonly CreateOrReplaceContentValidator _validator = new(new FakeUniqueNameSettings());

  [Fact(DisplayName = "It should accept a unique name whose display name and description are white space.")]
  public void Given_UniqueNameOnly_When_Validate_Then_Valid()
  {
    CreateOrReplaceContentPayload payload = new("Page", "Home")
    {
      DisplayName = "   ",
      Description = ""
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a display name and a description.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    CreateOrReplaceContentPayload payload = new("Page", "Home")
    {
      DisplayName = "Home Page",
      Description = "The home page."
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a unique name at the maximum length.")]
  public void Given_MaxUniqueName_When_Validate_Then_Valid()
  {
    CreateOrReplaceContentPayload payload = new("Page", new string('a', UniqueName.MaximumLength));

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a display name at the maximum length.")]
  public void Given_MaxDisplayName_When_Validate_Then_Valid()
  {
    CreateOrReplaceContentPayload payload = new("Page", "Home")
    {
      DisplayName = new string('a', DisplayName.MaximumLength)
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept field values with a non-empty key and value.")]
  public void Given_ValidFieldValues_When_Validate_Then_Valid()
  {
    CreateOrReplaceContentPayload payload = new("Page", "Home")
    {
      FieldValues = { ["Title"] = "Hello" }
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject an empty content type and unique name.")]
  public void Given_EmptyRequiredFields_When_Validate_Then_Errors()
  {
    CreateOrReplaceContentPayload payload = new(" ", " ");

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.ContentType) && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "It should reject an invalid unique name and display name.")]
  public void Given_InvalidProfile_When_Validate_Then_Errors()
  {
    CreateOrReplaceContentPayload payload = new("Page", "home name!")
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
    CreateOrReplaceContentPayload payload = new("Page", new string('a', UniqueName.MaximumLength + 1));

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "It should reject field values with an empty key.")]
  public void Given_EmptyFieldKey_When_Validate_Then_Error()
  {
    CreateOrReplaceContentPayload payload = new("Page", "Home")
    {
      FieldValues = { [""] = "Hello" }
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.ErrorCode == "NotEmptyValidator");
  }

  [Theory(DisplayName = "It should reject blank field values.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_BlankFieldValue_When_Validate_Then_Error(string value)
  {
    CreateOrReplaceContentPayload payload = new("Page", "Home")
    {
      FieldValues = { ["Title"] = value }
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.ErrorCode == "NotEmptyValidator");
  }
}
