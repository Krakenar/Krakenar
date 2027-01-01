using Krakenar.Core;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;
using Moq;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Infrastructure.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class TemplateRendererTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");
  private readonly TemplateRenderer _renderer = new();

  public TemplateRendererTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "RenderAsync: it should render a Razor template with variables and preserve the content type.")]
  public async Task Given_Variables_When_RenderAsync_Then_RenderedPlainText()
  {
    Template template = CreateTemplate(TemplateContent.PlainText("Hello @Model.Variable(\"first_name\")!"));
    Dictionary<Identifier, VariableValue> variables = new()
    {
      [new Identifier("first_name")] = new VariableValue("Ada")
    };

    TemplateContent result = await _renderer.RenderAsync(template, _locale, user: null, translator: null, variables, _cancellationToken);

    Assert.Equal(MediaTypeNames.Text.Plain, result.Type);
    Assert.Equal("Hello Ada!", result.Text);
  }

  [Fact(DisplayName = "RenderAsync: it should render HTML content and expose locale, user, and translations.")]
  public async Task Given_HtmlTemplateWithUserAndTranslator_When_RenderAsync_Then_Rendered()
  {
    Template template = CreateTemplate(TemplateContent.Html(
      "<p>@Model.Translate(\"Greeting\") @Model.User.UniqueName (@Model.Locale.Code)</p>"));
    User user = new(UserId.NewId(null), new UniqueName(_uniqueNameSettings, "ada"));
    Mock<ITranslator> translator = new();
    translator.Setup(x => x.Translate("Greeting")).Returns("Hello");

    TemplateContent result = await _renderer.RenderAsync(
      template, _locale, user, translator.Object, variables: null, _cancellationToken);

    Assert.Equal(MediaTypeNames.Text.Html, result.Type);
    Assert.Equal("<p>Hello ada (en)</p>", result.Text);
    translator.Verify(x => x.Translate("Greeting"), Times.Once);
  }

  [Fact(DisplayName = "RenderAsync: it should leave unknown variable keys unchanged.")]
  public async Task Given_MissingVariable_When_RenderAsync_Then_KeyReturned()
  {
    Template template = CreateTemplate(TemplateContent.PlainText("@Model.Variable(\"missing\")"));

    TemplateContent result = await _renderer.RenderAsync(
      template, _locale, user: null, translator: null, variables: null, _cancellationToken);

    Assert.Equal("missing", result.Text);
  }

  [Fact(DisplayName = "RenderAsync: it should trim variable keys before lookup.")]
  public async Task Given_PaddedVariableKey_When_RenderAsync_Then_ValueResolved()
  {
    Template template = CreateTemplate(TemplateContent.PlainText("@Model.Variable(\"  first_name  \")"));
    Dictionary<Identifier, VariableValue> variables = new()
    {
      [new Identifier("first_name")] = new VariableValue("Ada")
    };

    TemplateContent result = await _renderer.RenderAsync(
      template, _locale, user: null, translator: null, variables, _cancellationToken);

    Assert.Equal("Ada", result.Text);
  }

  [Fact(DisplayName = "RenderAsync: it should throw OperationCanceledException when the token is cancelled.")]
  public async Task Given_CancelledToken_When_RenderAsync_Then_OperationCanceledException()
  {
    Template template = CreateTemplate(TemplateContent.PlainText("Hi"));
    using CancellationTokenSource cts = new();
    cts.Cancel();

    await Assert.ThrowsAnyAsync<OperationCanceledException>(
      () => _renderer.RenderAsync(template, _locale, user: null, translator: null, variables: null, cts.Token));
  }

  [Fact(DisplayName = "RenderAsync: it should throw when the Razor template is invalid.")]
  public async Task Given_InvalidRazor_When_RenderAsync_Then_Exception()
  {
    Template template = CreateTemplate(TemplateContent.PlainText("@{"));

    await Assert.ThrowsAnyAsync<Exception>(
      () => _renderer.RenderAsync(template, _locale, user: null, translator: null, variables: null, _cancellationToken));
  }

  private Template CreateTemplate(TemplateContent content)
    => new(TemplateId.NewId(null), new UniqueName(_uniqueNameSettings, $"Template_{Guid.NewGuid():N}"), content);
}
