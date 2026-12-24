using FluentValidation;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Contents.Validators;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Contents.Queries;

public sealed record SearchPublishedContentsQuery(SearchPublishedContentsPayload Payload) : IQuery<SearchResults<PublishedContentLocaleDto>>;

internal sealed class SearchPublishedContentsQueryHandler : IQueryHandler<SearchPublishedContentsQuery, SearchResults<PublishedContentLocaleDto>>
{
  private readonly IPublishedContentQuerier _publishedContentQuerier;

  public SearchPublishedContentsQueryHandler(IPublishedContentQuerier publishedContentQuerier)
  {
    _publishedContentQuerier = publishedContentQuerier;
  }

  public async Task<SearchResults<PublishedContentLocaleDto>> HandleAsync(SearchPublishedContentsQuery query, CancellationToken cancellationToken)
  {
    SearchPublishedContentsPayload payload = query.Payload;
    new SearchPublishedContentsValidator().ValidateAndThrow(payload);

    return await _publishedContentQuerier.SearchAsync(payload, cancellationToken);
  }
}
