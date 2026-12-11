using FluentValidation;
using Krakenar.Contracts.Templates;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Templates;

[Trait(Traits.Category, Categories.Unit)]
public class TemplateContentTests
{
  [Fact(DisplayName = "ctor: it should trim and lowercase Type and trim Text.")]
  public void Given_ValidContent_When_ctor_Then_Normalized()
  {
    TemplateContent content = new("  TEXT/HTML  ", "  <p>Hello</p>  ");

    Assert.Equal(MediaTypeNames.Text.Html, content.Type);
    Assert.Equal("<p>Hello</p>", content.Text);
  }

  [Fact(DisplayName = "Factories: Html, PlainText, and Create should construct valid TemplateContent.")]
  public void Given_Factories_When_Called_Then_Constructed()
  {
    TemplateContent html = TemplateContent.Html("<h1>Hi</h1>");
    TemplateContent plain = TemplateContent.PlainText("Hi");
    TemplateContent fromInterface = TemplateContent.Create(plain);

    Assert.Equal(MediaTypeNames.Text.Html, html.Type);
    Assert.Equal("<h1>Hi</h1>", html.Text);
    Assert.Equal(MediaTypeNames.Text.Plain, plain.Type);
    Assert.Equal("Hi", plain.Text);
    Assert.Equal(plain, fromInterface);
  }

  [Theory(DisplayName = "ctor: it should throw ValidationException when Type is empty or unsupported.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("application/json")]
  [InlineData("text/xml")]
  public void Given_InvalidType_When_ctor_Then_ValidationException(string type)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new TemplateContent(type, "Body"));
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(TemplateContent.Type));
  }

  [Theory(DisplayName = "ctor: it should throw ValidationException when Text is empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyText_When_ctor_Then_ValidationException(string text)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new TemplateContent(MediaTypeNames.Text.Plain, text));
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(TemplateContent.Text) && e.ErrorCode == "NotEmptyValidator");
  }
}
