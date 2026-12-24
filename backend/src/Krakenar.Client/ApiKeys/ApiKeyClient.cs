using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Search;

namespace Krakenar.Client.ApiKeys;

internal sealed class ApiKeyClient : KrakenarClient, IApiKeyService
{
  private const string BasePath = "/api/keys";

  public ApiKeyClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<ApiKeyDto> AssignRoleAsync(Guid id, string role, IRequestOptions? options)
  {
    return (await PutAsync<ApiKeyDto>(new Uri($"{GetPath(id)}/roles/{role}", UriKind.Relative), payload: null, options)).GetValue();
  }

  public async Task<ApiKeyDto> AuthenticateAsync(AuthenticateApiKeyPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<ApiKeyDto>(new Uri($"{BasePath}/authenticate", UriKind.Relative), payload, options)).GetValue();
  }

  public async Task<CreateOrReplaceApiKeyResult> CreateOrReplaceAsync(CreateOrReplaceApiKeyPayload payload, Guid? id, IRequestOptions? options)
  {
    ApiResult<ApiKeyDto> result = id.HasValue
      ? await PutAsync<ApiKeyDto>(GetPath(id), payload, options)
      : await PostAsync<ApiKeyDto>(GetPath(), payload, options);
    return new CreateOrReplaceApiKeyResult(result.GetValue(), result.StatusCode == HttpStatusCode.Created);
  }

  public async Task<ApiKeyDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    return (await DeleteAsync<ApiKeyDto>(GetPath(id), options)).GetValue();
  }

  public async Task<ApiKeyDto?> ReadAsync(Guid id, IRequestOptions? options)
  {
    return (await GetAsync<ApiKeyDto>(GetPath(id), options)).Value;
  }

  public async Task<SearchResults<ApiKeyDto>> SearchAsync(SearchApiKeysPayload payload, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = payload.ToQueryParameters();
    if (payload.HasAuthenticated.HasValue)
    {
      parameters["authenticated"] = [payload.HasAuthenticated.Value];
    }
    if (payload.RoleId.HasValue)
    {
      parameters["role"] = [payload.RoleId.Value];
    }
    if (payload.IsExpired.HasValue)
    {
      parameters["expired"] = [payload.IsExpired.Value];
    }
    return (await GetAsync<SearchResults<ApiKeyDto>>(new Uri($"{BasePath}?{parameters.ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<ApiKeyDto> UnassignRoleAsync(Guid id, string role, IRequestOptions? options)
  {
    return (await DeleteAsync<ApiKeyDto>(new Uri($"{GetPath(id)}/roles/{role}", UriKind.Relative), options)).GetValue();
  }

  public async Task<ApiKeyDto> UpdateAsync(Guid id, UpdateApiKeyPayload payload, IRequestOptions? options)
  {
    return (await PatchAsync<ApiKeyDto>(GetPath(id), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
