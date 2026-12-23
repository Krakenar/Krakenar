using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;

namespace Krakenar.Client.Contents;

internal sealed class ContentTypeClient : KrakenarClient, IContentTypeService
{
  private const string BasePath = "/api/contents/types";

  public ContentTypeClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<CreateOrReplaceContentTypeResult> CreateOrReplaceAsync(CreateOrReplaceContentTypePayload payload, Guid? id, IRequestOptions? options)
  {
    ApiResult<ContentTypeDto> result = id.HasValue
      ? await PutAsync<ContentTypeDto>(GetPath(id), payload, options)
      : await PostAsync<ContentTypeDto>(GetPath(), payload, options);
    return new CreateOrReplaceContentTypeResult(result.GetValue(), result.StatusCode == HttpStatusCode.Created);
  }

  public async Task<ContentTypeDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    return (await DeleteAsync<ContentTypeDto>(GetPath(id), options)).GetValue();
  }

  public async Task<ContentTypeDto?> ReadAsync(Guid? id, string? uniqueName, IRequestOptions? options)
  {
    Dictionary<Guid, ContentTypeDto> contentTypes = new(capacity: 2);

    if (id.HasValue)
    {
      ContentTypeDto? contentType = (await GetAsync<ContentTypeDto>(GetPath(id), options)).Value;
      if (contentType is not null)
      {
        contentTypes[contentType.Id] = contentType;
      }
    }

    if (!string.IsNullOrWhiteSpace(uniqueName))
    {
      ContentTypeDto? contentType = (await GetAsync<ContentTypeDto>(new Uri($"{BasePath}/name:{uniqueName}", UriKind.Relative), options)).Value;
      if (contentType is not null)
      {
        contentTypes[contentType.Id] = contentType;
      }
    }

    if (contentTypes.Count > 1)
    {
      throw TooManyResultsException<ContentTypeDto>.ExpectedSingle(contentTypes.Count);
    }

    return contentTypes.Values.SingleOrDefault();
  }

  public async Task<SearchResults<ContentTypeDto>> SearchAsync(SearchContentTypesPayload payload, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = payload.ToQueryParameters();
    if (payload.IsInvariant.HasValue)
    {
      parameters["invariant"] = [payload.IsInvariant.Value];
    }
    return (await GetAsync<SearchResults<ContentTypeDto>>(new Uri($"{BasePath}?{parameters.ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<ContentTypeDto> UpdateAsync(Guid id, UpdateContentTypePayload payload, IRequestOptions? options)
  {
    return (await PatchAsync<ContentTypeDto>(GetPath(id), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
