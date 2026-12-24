using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Realms.Queries;

public sealed record ReadRealmQuery(Guid? Id, string? UniqueSlug) : IQuery<RealmDto?>;

internal sealed class ReadRealmQueryHandler : IQueryHandler<ReadRealmQuery, RealmDto?>
{
  private readonly IRealmQuerier _realmQuerier;

  public ReadRealmQueryHandler(IRealmQuerier realmQuerier)
  {
    _realmQuerier = realmQuerier;
  }

  public async Task<RealmDto?> HandleAsync(ReadRealmQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, RealmDto> realms = new(capacity: 2);

    if (query.Id.HasValue)
    {
      RealmDto? realm = await _realmQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (realm is not null)
      {
        realms[realm.Id] = realm;
      }
    }

    if (!string.IsNullOrWhiteSpace(query.UniqueSlug))
    {
      RealmDto? realm = await _realmQuerier.ReadAsync(query.UniqueSlug, cancellationToken);
      if (realm is not null)
      {
        realms[realm.Id] = realm;
      }
    }

    if (realms.Count > 1)
    {
      throw TooManyResultsException<RealmDto>.ExpectedSingle(realms.Count);
    }

    return realms.Values.SingleOrDefault();
  }
}
