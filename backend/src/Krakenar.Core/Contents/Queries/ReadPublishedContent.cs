using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Contents.Queries;

public sealed record ReadPublishedContentQuery(Guid? Id, PublishedContentKey? Key) : IQuery<PublishedContentDto?>;

internal sealed class ReadPublishedContentQueryHandler : IQueryHandler<ReadPublishedContentQuery, PublishedContentDto?>
{
  private readonly IPublishedContentQuerier _publishedContentQuerier;

  public ReadPublishedContentQueryHandler(IPublishedContentQuerier publishedContentQuerier)
  {
    _publishedContentQuerier = publishedContentQuerier;
  }

  public async Task<PublishedContentDto?> HandleAsync(ReadPublishedContentQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, PublishedContentDto> contents = new(capacity: 2);

    if (query.Id.HasValue)
    {
      PublishedContentDto? content = await _publishedContentQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (content is not null)
      {
        contents[content.Id] = content;
      }
    }

    if (query.Key is not null)
    {
      PublishedContentDto? content = await _publishedContentQuerier.ReadAsync(query.Key, cancellationToken);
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
