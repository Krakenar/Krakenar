using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Contents;

public record SearchContentTypesPayload : SearchPayload<ContentTypeSort>
{
  public bool? IsInvariant { get; set; }
}
