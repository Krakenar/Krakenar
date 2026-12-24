using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;

namespace Krakenar.Core.Contents.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateContentTypeValidatorTests
{
  private readonly UpdateContentTypeValidator _validator = new(new FakeUniqueNameSettings());

  [Fact(DisplayName = "It should accept a payload whose optional fields are absent or white space.")]
  public void Given_EmptyPayload_When_Validate_Then_Valid()
  {
    UpdateContentTypePayload payload = new()
    {
      UniqueName = "   ",
      DisplayName = new Optional<string>(null),
      Description = new Optional<string>("   ")
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a payload with only IsInvariant.")]
  public void Given_OnlyIsInvariant_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new UpdateContentTypePayload { IsInvariant = true }).IsValid);
    Assert.True(_validator.Validate(new UpdateContentTypePayload { IsInvariant = false }).IsValid);
  }

  [Fact(DisplayName = "It should accept a present display name and description.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    UpdateContentTypePayload payload = new()
    {
      IsInvariant = true,
      UniqueName = "Page",
      DisplayName = new Optional<string>("Web Page"),
      Description = new Optional<string>("A web page.")
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject a present value that breaks the same rules as create or replace.")]
  public void Given_InvalidProfile_When_Validate_Then_Errors()
  {
    UpdateContentTypePayload payload = new()
    {
      UniqueName = "page name",
      DisplayName = new Optional<string>(new string('a', DisplayName.MaximumLength + 1))
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "AllowedCharactersValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.DisplayName)) && error.ErrorCode == "MaximumLengthValidator");
  }
}
