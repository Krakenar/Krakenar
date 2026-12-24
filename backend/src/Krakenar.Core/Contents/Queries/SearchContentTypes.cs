using FluentValidation;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Contents.Validators;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Contents.Queries;

public sealed record SearchContentTypesQuery(SearchContentTypesPayload Payload) : IQuery<SearchResults<ContentTypeDto>>;

internal sealed class SearchContentTypesQueryHandler : IQueryHandler<SearchContentTypesQuery, SearchResults<ContentTypeDto>>
{
  private readonly IContentTypeQuerier _contentTypeQuerier;

  public SearchContentTypesQueryHandler(IContentTypeQuerier contentTypeQuerier)
  {
    _contentTypeQuerier = contentTypeQuerier;
  }

  public async Task<SearchResults<ContentTypeDto>> HandleAsync(SearchContentTypesQuery query, CancellationToken cancellationToken)
  {
    SearchContentTypesPayload payload = query.Payload;
    new SearchContentTypesValidator().ValidateAndThrow(payload);

    return await _contentTypeQuerier.SearchAsync(payload, cancellationToken);
  }
}
