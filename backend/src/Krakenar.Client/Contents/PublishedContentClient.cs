using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;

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
      string path = $"{BasePath}/types/{key.ContentType}/published/name:{key.UniqueName}";
      if (!string.IsNullOrWhiteSpace(key.Language))
      {
        Dictionary<string, List<object?>> parameters = new(capacity: 1)
        {
          ["language"] = [key.Language.Trim()]
        };
        path = $"{path}?{parameters.ToQueryString()}";
      }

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
}
