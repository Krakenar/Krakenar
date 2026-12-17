using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Contents;

public interface IContentTypeService
{
  Task<CreateOrReplaceContentTypeResult> CreateOrReplaceAsync(CreateOrReplaceContentTypePayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<ContentTypeDto> DeleteAsync(Guid id, IRequestOptions? options = null);
  Task<ContentTypeDto?> ReadAsync(Guid? id = null, string? uniqueName = null, IRequestOptions? options = null);
  Task<SearchResults<ContentTypeDto>> SearchAsync(SearchContentTypesPayload payload, IRequestOptions? options = null);
  Task<ContentTypeDto> UpdateAsync(Guid id, UpdateContentTypePayload payload, IRequestOptions? options = null);
}
