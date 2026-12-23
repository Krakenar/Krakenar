using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Contents;

public record SearchPublishedContentsPayload : SearchPayload<PublishedContentSort>
{
  public Guid? ContentTypeId { get; set; }
  public Guid? LanguageId { get; set; }
}
