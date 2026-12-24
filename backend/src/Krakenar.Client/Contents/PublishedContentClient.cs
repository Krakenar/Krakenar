using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;

namespace Krakenar.Client.Contents;

internal sealed class PublishedContentClient : KrakenarClient, IPublishedContentService
{
  private const string BasePath = "/api/contents";

  public PublishedContentClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<PublishedContentDto?> ReadAsync(Guid? id, PublishedContentKey? key, CancellationToken cancellationToken)
  {
    RequestOptions options = new(cancellationToken);
    Dictionary<Guid, PublishedContentDto> contents = new(capacity: 2);

    if (id.HasValue)
    {
      PublishedContentDto? content = (await GetAsync<PublishedContentDto>(new Uri($"{BasePath}/{id}/published", UriKind.Relative), options)).Value;
      if (content is not null)
      {
        contents[content.Id] = content;
      }
    }

    if (key is not null)
    {
      Dictionary<string, List<object?>> parameters = new(capacity: 1);
      if (!string.IsNullOrWhiteSpace(key.Language))
      {
        parameters["languages"] = [key.Language.Trim()];
      }
      string path = $"{BasePath}/types/{key.ContentType}/published/name:{key.UniqueName}?{parameters.ToQueryString()}";

      PublishedContentDto? content = (await GetAsync<PublishedContentDto>(new Uri(path, UriKind.Relative), options)).Value;
      if (content is not null)
      {
        contents[content.Id] = content;
      }
    }

    if (contents.Count > 1)
    {
      throw TooManyResultsException<PublishedContentDto>.ExpectedSingle(contents.Count);
    }

    return contents.Values.SingleOrDefault();
  }

  public async Task<SearchResults<PublishedContentLocaleDto>> SearchAsync(SearchPublishedContentsPayload payload, CancellationToken cancellationToken)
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
    return (await GetAsync<SearchResults<PublishedContentLocaleDto>>(new Uri($"{BasePath}/published?{parameters.ToQueryString()}", UriKind.Relative), new RequestOptions(cancellationToken))).GetValue();
  }
}
