using Krakenar.Contracts.Contents;
using Logitar.CQRS;

namespace Krakenar.Core.Contents.Queries;

public sealed record ReadPublishedContentQuery(Guid Id) : IQuery<PublishedContentDto?>;

internal sealed class ReadPublishedContentQueryHandler : IQueryHandler<ReadPublishedContentQuery, PublishedContentDto?>
{
  private readonly IPublishedContentQuerier _publishedContentQuerier;

  public ReadPublishedContentQueryHandler(IPublishedContentQuerier publishedContentQuerier)
  {
    _publishedContentQuerier = publishedContentQuerier;
  }

  public async Task<PublishedContentDto?> HandleAsync(ReadPublishedContentQuery query, CancellationToken cancellationToken)
  {
    return await _publishedContentQuerier.ReadAsync(query.Id, cancellationToken);
  }
}
