using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Templates;

public record SearchTemplatesPayload : SearchPayload<TemplateSort>
{
  public string? ContentType { get; set; }
}
