using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;

namespace Krakenar.Core.Contents;

public interface IPublishedContentQuerier
{
  Task<PublishedContentDto?> ReadAsync(Guid id, CancellationToken cancellationToken = default);
  Task<PublishedContentDto?> ReadAsync(PublishedContentKey key, CancellationToken cancellationToken = default);

  Task<SearchResults<PublishedContentLocaleDto>> SearchAsync(SearchPublishedContentsPayload payload, CancellationToken cancellationToken = default);
}
