using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Contents;

public interface IPublishedContentService
{
  Task<PublishedContentDto?> ReadAsync(Guid? id = null, PublishedContentKey? key = null, IRequestOptions? options = null);
  Task<SearchResults<PublishedContentLocaleDto>> SearchAsync(SearchPublishedContentsPayload payload, IRequestOptions? options = null);
}
