using FluentValidation.Results;
using Krakenar.Contracts.Templates;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Templates.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class TemplateContentValidatorTests
{
  private readonly TemplateContentValidator _validator = new();

  [Theory(DisplayName = "Validate: it should succeed for valid HTML and plain text content.")]
  [InlineData(MediaTypeNames.Text.Html, "<p>Hello</p>")]
  [InlineData(MediaTypeNames.Text.Plain, "Hello")]
  [InlineData("TEXT/HTML", "Body")]
  public void Given_ValidContent_When_Validate_Then_Valid(string type, string text)
  {
    TemplateContentDto content = new(type, text);

    ValidationResult result = _validator.Validate(content);

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when Type is empty or unsupported.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("application/json")]
  public void Given_InvalidType_When_Validate_Then_Invalid(string type)
  {
    TemplateContentDto content = new(type, "Body");

    ValidationResult result = _validator.Validate(content);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ITemplateContent.Type));
  }

  [Theory(DisplayName = "Validate: it should fail when Text is empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyText_When_Validate_Then_Invalid(string text)
  {
    TemplateContentDto content = new(MediaTypeNames.Text.Plain, text);

    ValidationResult result = _validator.Validate(content);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ITemplateContent.Text) && e.ErrorCode == "NotEmptyValidator");
  }
}
