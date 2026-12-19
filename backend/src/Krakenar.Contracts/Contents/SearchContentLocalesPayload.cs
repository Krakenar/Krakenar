using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Contents;

public record SearchContentLocalesPayload : SearchPayload<ContentSort>
{
  public Guid? ContentTypeId { get; set; }
  public Guid? LanguageId { get; set; }
}
