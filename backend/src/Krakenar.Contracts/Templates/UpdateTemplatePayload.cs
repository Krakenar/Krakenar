namespace Krakenar.Contracts.Templates;

public record UpdateTemplatePayload
{
  public string? UniqueName { get; set; }
  public Optional<string>? DisplayName { get; set; }
  public Optional<string>? Description { get; set; }

  public Optional<string>? Subject { get; set; }
  public TemplateContentDto? Content { get; set; }
}
