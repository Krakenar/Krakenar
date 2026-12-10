using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.ApiKeys;

public interface IApiKeyService
{
  Task<ApiKeyDto> AssignRoleAsync(Guid id, string role, IRequestOptions? options = null);
  Task<ApiKeyDto> AuthenticateAsync(AuthenticateApiKeyPayload payload, IRequestOptions? options = null);
  Task<CreateOrReplaceApiKeyResult> CreateOrReplaceAsync(CreateOrReplaceApiKeyPayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<ApiKeyDto> DeleteAsync(Guid id, IRequestOptions? options = null);
  Task<ApiKeyDto?> ReadAsync(Guid id, IRequestOptions? options = null);
  Task<SearchResults<ApiKeyDto>> SearchAsync(SearchApiKeysPayload payload, IRequestOptions? options = null);
  Task<ApiKeyDto> UnassignRoleAsync(Guid id, string role, IRequestOptions? options = null);
  Task<ApiKeyDto> UpdateAsync(Guid id, UpdateApiKeyPayload payload, IRequestOptions? options = null);
}
