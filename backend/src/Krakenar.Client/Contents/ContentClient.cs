using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;

namespace Krakenar.Client.Contents;

internal sealed class ContentClient : KrakenarClient, IContentService
{
  private const string BasePath = "/api/contents";

  public ContentClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<CreateOrReplaceContentResult> CreateOrReplaceAsync(CreateOrReplaceContentPayload payload, Guid? id, IRequestOptions? options)
  {
    ApiResult<ContentDto> result = id.HasValue
      ? await PutAsync<ContentDto>(GetPath(id), payload, options)
      : await PostAsync<ContentDto>(GetPath(), payload, options);
    return new CreateOrReplaceContentResult(result.GetValue(), result.StatusCode == HttpStatusCode.Created);
  }

  public async Task<ContentDto> DeleteAsync(Guid id, string? language, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = new(capacity: 1);
    if (!string.IsNullOrWhiteSpace(language))
    {
      parameters["language"] = [language.Trim()];
    }
    return (await DeleteAsync<ContentDto>(new Uri($"{GetPath(id)}?{parameters.ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<ContentDto> PublishAsync(Guid id, string? language, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = new(capacity: 1);
    if (!string.IsNullOrWhiteSpace(language))
    {
      parameters["language"] = [language.Trim()];
    }
    return (await PostAsync<ContentDto>(new Uri($"{GetPath(id)}/publish?{parameters.ToQueryString()}", UriKind.Relative), payload: null, options)).GetValue();
  }

  public async Task<ContentDto?> ReadAsync(Guid id, IRequestOptions? options)
  {
    return (await GetAsync<ContentDto>(GetPath(id), options)).Value;
  }

  public async Task<ContentDto> SaveLocaleAsync(Guid id, string language, SaveContentLocalePayload payload, IRequestOptions? options)
  {
    return (await PutAsync<ContentDto>(new Uri($"{GetPath(id)}/locales/{language}", UriKind.Relative), payload, options)).GetValue();
  }

  public async Task<SearchResults<ContentLocaleDto>> SearchLocalesAsync(SearchContentLocalesPayload payload, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = payload.ToQueryParameters();
    if (payload.ContentTypeId.HasValue)
    {
      parameters["type"] = [payload.ContentTypeId.Value];
    }
    if (payload.LanguageId.HasValue)
    {
      parameters["language"] = [payload.LanguageId.Value];
    }
    return (await GetAsync<SearchResults<ContentLocaleDto>>(new Uri($"{BasePath}?{parameters.ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<ContentDto> UnpublishAsync(Guid id, string? language, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = new(capacity: 1);
    if (!string.IsNullOrWhiteSpace(language))
    {
      parameters["language"] = [language.Trim()];
    }
    return (await PostAsync<ContentDto>(new Uri($"{GetPath(id)}/unpublish?{parameters.ToQueryString()}", UriKind.Relative), payload: null, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
