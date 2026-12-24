using Krakenar.Contracts.Contents;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Contents.Queries;

public sealed record ReadContentQuery(Guid Id) : IQuery<ContentDto?>;

internal sealed class ReadContentQueryHandler : IQueryHandler<ReadContentQuery, ContentDto?>
{
  private readonly IContentQuerier _contentQuerier;

  public ReadContentQueryHandler(IContentQuerier contentQuerier)
  {
    _contentQuerier = contentQuerier;
  }

  public async Task<ContentDto?> HandleAsync(ReadContentQuery query, CancellationToken cancellationToken)
  {
    return await _contentQuerier.ReadAsync(query.Id, cancellationToken);
  }
}
