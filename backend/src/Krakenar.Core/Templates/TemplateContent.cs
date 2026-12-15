using FluentValidation;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Templates.Validators;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Templates;

public sealed record TemplateContent : ITemplateContent
{
  public string Type { get; }
  public string Text { get; }

  public TemplateContent(string type, string text)
  {
    Type = Format(type);
    Text = text.Trim();
    new TemplateContentValidator().ValidateAndThrow(this);
  }

  public static TemplateContent Create(ITemplateContent content) => new(content.Type, content.Text);
  public static string Format(string type) => type.Trim().ToLowerInvariant();
  public static TemplateContent Html(string text) => new(MediaTypeNames.Text.Html, text);
  public static TemplateContent PlainText(string text) => new(MediaTypeNames.Text.Plain, text);

  public TemplateContent Create(string text) => new(Type, text);
}
