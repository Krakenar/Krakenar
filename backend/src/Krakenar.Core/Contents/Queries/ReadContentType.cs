using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Contents.Queries;

public sealed record ReadContentTypeQuery(Guid? Id, string? UniqueName) : IQuery<ContentTypeDto?>;

internal sealed class ReadContentTypeQueryHandler : IQueryHandler<ReadContentTypeQuery, ContentTypeDto?>
{
  private readonly IContentTypeQuerier _contentTypeQuerier;

  public ReadContentTypeQueryHandler(IContentTypeQuerier contentTypeQuerier)
  {
    _contentTypeQuerier = contentTypeQuerier;
  }

  public async Task<ContentTypeDto?> HandleAsync(ReadContentTypeQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, ContentTypeDto> contentTypes = new(capacity: 2);

    if (query.Id.HasValue)
    {
      ContentTypeDto? contentType = await _contentTypeQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (contentType is not null)
      {
        contentTypes[contentType.Id] = contentType;
      }
    }

    if (!string.IsNullOrWhiteSpace(query.UniqueName))
    {
      ContentTypeDto? contentType = await _contentTypeQuerier.ReadAsync(query.UniqueName, cancellationToken);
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
}
