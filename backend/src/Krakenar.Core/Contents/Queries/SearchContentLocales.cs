using FluentValidation;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Contents.Validators;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Contents.Queries;

public sealed record SearchContentLocalesQuery(SearchContentLocalesPayload Payload) : IQuery<SearchResults<ContentLocaleDto>>;

internal sealed class SearchContentLocalesQueryHandler : IQueryHandler<SearchContentLocalesQuery, SearchResults<ContentLocaleDto>>
{
  private readonly IContentQuerier _contentQuerier;

  public SearchContentLocalesQueryHandler(IContentQuerier contentQuerier)
  {
    _contentQuerier = contentQuerier;
  }

  public async Task<SearchResults<ContentLocaleDto>> HandleAsync(SearchContentLocalesQuery query, CancellationToken cancellationToken)
  {
    SearchContentLocalesPayload payload = query.Payload;
    new SearchContentLocalesValidator().ValidateAndThrow(payload);

    return await _contentQuerier.SearchLocalesAsync(payload, cancellationToken);
  }
}
