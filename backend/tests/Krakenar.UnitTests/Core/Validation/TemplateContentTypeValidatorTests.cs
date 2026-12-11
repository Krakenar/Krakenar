using FluentValidation;
using FluentValidation.Results;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class TemplateContentTypeValidatorTests
{
  private sealed record Model(string ContentType);

  private sealed class ModelValidator : AbstractValidator<Model>
  {
    public ModelValidator(IEnumerable<string>? types = null)
    {
      RuleFor(x => x.ContentType).SetValidator(new TemplateContentTypeValidator<Model>(types));
    }
  }

  [Theory(DisplayName = "IsValid: it should succeed for default HTML and plain text types (case-insensitive).")]
  [InlineData(MediaTypeNames.Text.Html)]
  [InlineData(MediaTypeNames.Text.Plain)]
  [InlineData("TEXT/HTML")]
  [InlineData("Text/Plain")]
  public void Given_DefaultAllowedType_When_Validate_Then_Valid(string contentType)
  {
    ModelValidator validator = new();

    ValidationResult result = validator.Validate(new Model(contentType));

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "IsValid: it should fail for unsupported types with TemplateContentTypeValidator error code.")]
  [InlineData("")]
  [InlineData("application/json")]
  [InlineData("text/xml")]
  public void Given_UnsupportedType_When_Validate_Then_Invalid(string contentType)
  {
    ModelValidator validator = new();

    ValidationResult result = validator.Validate(new Model(contentType));

    Assert.False(result.IsValid);
    ValidationFailure failure = Assert.Single(result.Errors);
    Assert.Equal(nameof(Model.ContentType), failure.PropertyName);
    Assert.Equal("TemplateContentTypeValidator", failure.ErrorCode);
    Assert.Contains(MediaTypeNames.Text.Html, failure.ErrorMessage);
    Assert.Contains(MediaTypeNames.Text.Plain, failure.ErrorMessage);
  }

  [Fact(DisplayName = "ctor: it should support custom allowed types and normalize them to lowercase.")]
  public void Given_CustomTypes_When_Validate_Then_UsesCustomTypes()
  {
    TemplateContentTypeValidator<Model> propertyValidator = new(["Application/JSON", "Text/Markdown"]);
    Assert.Contains("application/json", propertyValidator.Types);
    Assert.Contains("text/markdown", propertyValidator.Types);

    ModelValidator validator = new(["Application/JSON", "Text/Markdown"]);
    Assert.True(validator.Validate(new Model("application/json")).IsValid);
    Assert.True(validator.Validate(new Model("TEXT/MARKDOWN")).IsValid);
    Assert.False(validator.Validate(new Model(MediaTypeNames.Text.Html)).IsValid);
  }

  [Fact(DisplayName = "ctor: it should reject all values when custom types collection is empty.")]
  public void Given_EmptyCustomTypes_When_Validate_Then_Invalid()
  {
    ModelValidator validator = new([]);

    ValidationResult result = validator.Validate(new Model(MediaTypeNames.Text.Plain));

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.ErrorCode == "TemplateContentTypeValidator");
  }
}
