using Krakenar.Contracts.Actors;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.ApiKeys;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class ApiKeyQuerier : IApiKeyQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public ApiKeyQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<ApiKeyDto> ReadAsync(ApiKey apiKey, CancellationToken cancellationToken)
  {
    return await ReadAsync(apiKey.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The API key entity 'StreamId={apiKey.Id}' was not found.");
  }
  public async Task<ApiKeyDto?> ReadAsync(ApiKeyId id, CancellationToken cancellationToken)
  {
    ApiKeyEntity? apiKey = await _database.ApiKeys.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return apiKey is null ? null : await MapAsync(apiKey, cancellationToken);
  }
  public async Task<ApiKeyDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    ApiKeyEntity? apiKey = await _database.ApiKeys.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return apiKey is null ? null : await MapAsync(apiKey, cancellationToken);
  }

  public async Task<SearchResults<ApiKeyDto>> SearchAsync(SearchApiKeysPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<ApiKeyEntity> query = _database.ApiKeys.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => apiKey => EF.Functions.Like(apiKey.DisplayName, pattern, @"\"));

    if (payload.HasAuthenticated.HasValue)
    {
      query = payload.HasAuthenticated.Value ? query.Where(x => x.AuthenticatedOn != null) : query.Where(x => x.AuthenticatedOn == null);
    }
    if (payload.RoleId.HasValue)
    {
      Guid roleId = payload.RoleId.Value;
      query = query.Where(x => x.Roles.Any(y => y.Role!.Id == roleId));
    }
    if (payload.IsExpired.HasValue)
    {
      DateTime moment = DateTime.UtcNow;
      query = payload.IsExpired.Value
        ? query.Where(x => x.ExpiresOn != null && x.ExpiresOn <= moment)
        : query.Where(x => x.ExpiresOn == null || x.ExpiresOn > moment);
    }

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<ApiKeyDto>(total);
    }

    IOrderedQueryable<ApiKeyEntity>? ordered = null;
    foreach (SortOption<ApiKeySort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case ApiKeySort.AuthenticatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.AuthenticatedOn) : query.OrderBy(x => x.AuthenticatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.AuthenticatedOn) : ordered.ThenBy(x => x.AuthenticatedOn));
          break;
        case ApiKeySort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case ApiKeySort.DisplayName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisplayName) : query.OrderBy(x => x.DisplayName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisplayName) : ordered.ThenBy(x => x.DisplayName));
          break;
        case ApiKeySort.ExpiresOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.ExpiresOn) : query.OrderBy(x => x.ExpiresOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.ExpiresOn) : ordered.ThenBy(x => x.ExpiresOn));
          break;
        case ApiKeySort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.DisplayName) : ordered.ThenBy(x => x.ApiKeyId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    ApiKeyEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<ApiKeyDto> apiKeys = await MapAsync(entities, cancellationToken);

    return new SearchResults<ApiKeyDto>(apiKeys, total);
  }

  private async Task<ApiKeyDto> MapAsync(ApiKeyEntity apiKey, CancellationToken cancellationToken)
  {
    return (await MapAsync([apiKey], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<ApiKeyDto>> MapAsync(IEnumerable<ApiKeyEntity> apiKeys, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = apiKeys.SelectMany(apiKey => apiKey.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return apiKeys.Select(mapper.ToApiKey).ToList().AsReadOnly();
  }
}
