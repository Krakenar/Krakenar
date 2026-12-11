namespace Krakenar.Contracts.Templates;

public record TemplateContentDto : ITemplateContent
{
  public string Type { get; set; } = string.Empty;
  public string Text { get; set; } = string.Empty;

  public TemplateContentDto()
  {
  }

  public TemplateContentDto(ITemplateContent content) : this(content.Type, content.Text)
  {
  }

  public TemplateContentDto(string type, string text)
  {
    Type = type;
    Text = text;
  }
}
