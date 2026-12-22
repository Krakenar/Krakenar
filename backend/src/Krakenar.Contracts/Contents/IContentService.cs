using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Contents;

public interface IContentService
{
  Task<CreateOrReplaceContentResult> CreateOrReplaceAsync(CreateOrReplaceContentPayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<ContentDto> DeleteAsync(Guid id, string? language = null, IRequestOptions? options = null);
  Task<ContentDto?> ReadAsync(Guid id, IRequestOptions? options = null);
  Task<ContentDto> SaveLocaleAsync(Guid id, SaveContentLocalePayload payload, string? language = null, IRequestOptions? options = null);
  Task<SearchResults<ContentLocaleDto>> SearchLocalesAsync(SearchContentLocalesPayload payload, IRequestOptions? options = null);
}
