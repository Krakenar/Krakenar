using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Settings;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Templates.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateTemplateValidatorTests
{
  private readonly UpdateTemplateValidator _validator = new(new UniqueNameSettings());

  [Fact(DisplayName = "Validate: it should succeed for an empty payload or valid partial updates.")]
  public void Given_ValidPayloads_When_Validate_Then_Valid()
  {
    UpdateTemplatePayload empty = new();
    UpdateTemplatePayload valid = new()
    {
      UniqueName = "WelcomeV2",
      DisplayName = new Optional<string>(new string('d', DisplayName.MaximumLength)),
      Subject = new Optional<string>(new string('s', TemplateSubject.MaximumLength)),
      Content = new TemplateContentDto(MediaTypeNames.Text.Plain, "Hi")
    };
    UpdateTemplatePayload clearing = new()
    {
      DisplayName = new Optional<string>(null),
      Description = new Optional<string>("   "),
      Subject = new Optional<string>(null)
    };

    Assert.True(_validator.Validate(empty).IsValid);
    Assert.True(_validator.Validate(valid).IsValid);
    Assert.True(_validator.Validate(clearing).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when optional fields exceed maximum lengths or Content is invalid.")]
  public void Given_InvalidFields_When_Validate_Then_Invalid()
  {
    UpdateTemplatePayload payload = new()
    {
      UniqueName = new string('u', UniqueName.MaximumLength + 1),
      DisplayName = new Optional<string>(new string('d', DisplayName.MaximumLength + 1)),
      Subject = new Optional<string>(new string('s', TemplateSubject.MaximumLength + 1)),
      Content = new TemplateContentDto("text/xml", "")
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateTemplatePayload.UniqueName));
    Assert.Contains(result.Errors, e => e.PropertyName == "DisplayName.Value");
    Assert.Contains(result.Errors, e => e.PropertyName == "Subject.Value");
    Assert.Contains(result.Errors, e => e.PropertyName == "Content.Type");
    Assert.Contains(result.Errors, e => e.PropertyName == "Content.Text");
  }
}
