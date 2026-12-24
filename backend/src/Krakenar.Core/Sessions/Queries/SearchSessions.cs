using FluentValidation;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Sessions.Validators;

namespace Krakenar.Core.Sessions.Queries;

public sealed record SearchSessionsQuery(SearchSessionsPayload Payload) : IQuery<SearchResults<SessionDto>>;

internal sealed class SearchSessionsQueryHandler : IQueryHandler<SearchSessionsQuery, SearchResults<SessionDto>>
{
  private readonly ISessionQuerier _sessionQuerier;

  public SearchSessionsQueryHandler(ISessionQuerier sessionQuerier)
  {
    _sessionQuerier = sessionQuerier;
  }

  public async Task<SearchResults<SessionDto>> HandleAsync(SearchSessionsQuery query, CancellationToken cancellationToken)
  {
    SearchSessionsPayload payload = query.Payload;
    new SearchSessionsValidator().ValidateAndThrow(payload);

    return await _sessionQuerier.SearchAsync(payload, cancellationToken);
  }
}
