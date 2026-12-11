using FluentValidation.Results;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Settings;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Templates.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceTemplateValidatorTests
{
  private readonly CreateOrReplaceTemplateValidator _validator = new(new UniqueNameSettings());

  [Fact(DisplayName = "Validate: it should succeed for a valid payload at maximum length boundaries.")]
  public void Given_ValidPayloadAtMaxLengths_When_Validate_Then_Valid()
  {
    CreateOrReplaceTemplatePayload payload = new()
    {
      UniqueName = new string('a', UniqueName.MaximumLength),
      DisplayName = new string('b', DisplayName.MaximumLength),
      Description = "Description",
      Subject = new string('c', TemplateSubject.MaximumLength),
      Content = new TemplateContentDto(MediaTypeNames.Text.Html, "<p>Hello</p>")
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when UniqueName is empty or exceeds MaximumLength.")]
  public void Given_InvalidUniqueName_When_Validate_Then_Invalid()
  {
    CreateOrReplaceTemplatePayload empty = new() { UniqueName = "", Content = new TemplateContentDto(MediaTypeNames.Text.Plain, "Hi") };
    CreateOrReplaceTemplatePayload overMax = new() { UniqueName = new string('a', UniqueName.MaximumLength + 1), Content = new TemplateContentDto(MediaTypeNames.Text.Plain, "Hi") };

    Assert.False(_validator.Validate(empty).IsValid);
    ValidationResult overResult = _validator.Validate(overMax);
    Assert.False(overResult.IsValid);
    Assert.Contains(overResult.Errors, e => e.PropertyName == nameof(CreateOrReplaceTemplatePayload.UniqueName) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Subject exceeds TemplateSubject.MaximumLength or Content is invalid.")]
  public void Given_OverMaxSubjectAndInvalidContent_When_Validate_Then_Invalid()
  {
    CreateOrReplaceTemplatePayload payload = new()
    {
      UniqueName = "Welcome",
      Subject = new string('s', TemplateSubject.MaximumLength + 1),
      Content = new TemplateContentDto("application/json", "")
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrReplaceTemplatePayload.Subject) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == "Content.Type");
    Assert.Contains(result.Errors, e => e.PropertyName == "Content.Text");
  }
}
