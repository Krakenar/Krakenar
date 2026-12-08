using FluentValidation;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Sessions.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Sessions.Queries;

public record SearchSessionsQuery(SearchSessionsPayload Payload) : IQuery<SearchResults<SessionDto>>;

public class SearchSessionsQueryHandler : IQueryHandler<SearchSessionsQuery, SearchResults<SessionDto>>
{
  protected virtual ISessionQuerier SessionQuerier { get; }

  public SearchSessionsQueryHandler(ISessionQuerier roleQuerier)
  {
    SessionQuerier = roleQuerier;
  }

  public virtual async Task<SearchResults<SessionDto>> HandleAsync(SearchSessionsQuery query, CancellationToken cancellationToken)
  {
    SearchSessionsPayload payload = query.Payload;
    new SearchSessionsValidator().ValidateAndThrow(payload);

    return await SessionQuerier.SearchAsync(payload, cancellationToken);
  }
}
