using Krakenar.Contracts.Realms;
using Logitar.CQRS;

namespace Krakenar.Core.Realms.Queries;

public record ReadRealmQuery(Guid? Id, string? UniqueSlug) : IQuery<RealmDto?>;

public class ReadRealmQueryHandler : IQueryHandler<ReadRealmQuery, RealmDto?>
{
  protected virtual IRealmQuerier RealmQuerier { get; }

  public ReadRealmQueryHandler(IRealmQuerier realmQuerier)
  {
    RealmQuerier = realmQuerier;
  }

  public virtual async Task<RealmDto?> HandleAsync(ReadRealmQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, RealmDto> realms = new(capacity: 2);

    if (query.Id.HasValue)
    {
      RealmDto? realm = await RealmQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (realm is not null)
      {
        realms[realm.Id] = realm;
      }
    }

    if (!string.IsNullOrWhiteSpace(query.UniqueSlug))
    {
      RealmDto? realm = await RealmQuerier.ReadAsync(query.UniqueSlug, cancellationToken);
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
