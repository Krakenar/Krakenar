using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;

namespace Krakenar.Core.Contents;

public interface IContentTypeQuerier
{
  Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
  Task<ContentTypeId?> FindIdAsync(string uniqueName, CancellationToken cancellationToken = default);

  Task<ContentTypeDto> ReadAsync(ContentType contentType, CancellationToken cancellationToken = default);
  Task<ContentTypeDto?> ReadAsync(ContentTypeId id, CancellationToken cancellationToken = default);
  Task<ContentTypeDto?> ReadAsync(Guid id, CancellationToken cancellationToken = default);
  Task<ContentTypeDto?> ReadAsync(string uniqueName, CancellationToken cancellationToken = default);

  Task<SearchResults<ContentTypeDto>> SearchAsync(SearchContentTypesPayload payload, CancellationToken cancellationToken = default);
}
