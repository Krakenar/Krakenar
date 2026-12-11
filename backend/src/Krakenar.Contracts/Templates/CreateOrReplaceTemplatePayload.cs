namespace Krakenar.Contracts.Templates;

public record CreateOrReplaceTemplatePayload
{
  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public string? Subject { get; set; }
  public TemplateContentDto Content { get; set; } = new();

  public CreateOrReplaceTemplatePayload()
  {
  }

  public CreateOrReplaceTemplatePayload(string uniqueName, TemplateContentDto content)
  {
    UniqueName = uniqueName;

    Content = content;
  }
}
