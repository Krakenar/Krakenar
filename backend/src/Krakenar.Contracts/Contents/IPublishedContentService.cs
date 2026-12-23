using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Contents;

public interface IPublishedContentService
{
  Task<PublishedContentDto?> ReadAsync(Guid? id = null, PublishedContentKey? key = null, CancellationToken cancellationToken = default);
  Task<SearchResults<PublishedContentLocaleDto>> SearchAsync(SearchPublishedContentsPayload payload, CancellationToken cancellationToken = default);
}
