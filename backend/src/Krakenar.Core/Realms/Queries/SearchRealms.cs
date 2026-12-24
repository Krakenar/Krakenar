using FluentValidation;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Realms.Validators;

namespace Krakenar.Core.Realms.Queries;

public sealed record SearchRealmsQuery(SearchRealmsPayload Payload) : IQuery<SearchResults<RealmDto>>;

internal sealed class SearchRealmsQueryHandler : IQueryHandler<SearchRealmsQuery, SearchResults<RealmDto>>
{
  private readonly IRealmQuerier _realmQuerier;

  public SearchRealmsQueryHandler(IRealmQuerier realmQuerier)
  {
    _realmQuerier = realmQuerier;
  }

  public async Task<SearchResults<RealmDto>> HandleAsync(SearchRealmsQuery query, CancellationToken cancellationToken)
  {
    SearchRealmsPayload payload = query.Payload;
    new SearchRealmsValidator().ValidateAndThrow(payload);

    return await _realmQuerier.SearchAsync(payload, cancellationToken);
  }
}
