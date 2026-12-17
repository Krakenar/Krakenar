using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Roles;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class RoleQuerier : IRoleQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public RoleQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<RoleId?> FindIdAsync(string uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Roles.AsNoTracking()
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : new RoleId(streamId);
  }

  public async Task<RoleDto> ReadAsync(Role role, CancellationToken cancellationToken)
  {
    return await ReadAsync(role.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The role entity 'StreamId={role.Id}' was not found.");
  }
  public async Task<RoleDto?> ReadAsync(RoleId id, CancellationToken cancellationToken)
  {
    RoleEntity? role = await _database.Roles.AsNoTracking()
      .Include(x => x.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return role is null ? null : await MapAsync(role, cancellationToken);
  }
  public async Task<RoleDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    RoleEntity? role = await _database.Roles.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return role is null ? null : await MapAsync(role, cancellationToken);
  }
  public async Task<RoleDto?> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    RoleEntity? role = await _database.Roles.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName), cancellationToken);
    return role is null ? null : await MapAsync(role, cancellationToken);
  }

  public async Task<SearchResults<RoleDto>> SearchAsync(SearchRolesPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<RoleEntity> query = _database.Roles.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => role
        => EF.Functions.Like(role.UniqueName, pattern, @"\")
        || EF.Functions.Like(role.DisplayName, pattern, @"\"));

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<RoleDto>(total);
    }

    IOrderedQueryable<RoleEntity>? ordered = null;
    foreach (SortOption<RoleSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case RoleSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case RoleSort.DisplayName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisplayName ?? x.UniqueName) : query.OrderBy(x => x.DisplayName ?? x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.DisplayName ?? x.UniqueName));
          break;
        case RoleSort.UniqueName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UniqueName) : query.OrderBy(x => x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UniqueName) : ordered.ThenBy(x => x.UniqueName));
          break;
        case RoleSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.RoleId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    RoleEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<RoleDto> roles = await MapAsync(entities, cancellationToken);

    return new SearchResults<RoleDto>(roles, total);
  }

  private async Task<RoleDto> MapAsync(RoleEntity role, CancellationToken cancellationToken)
  {
    return (await MapAsync([role], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<RoleDto>> MapAsync(IEnumerable<RoleEntity> roles, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = roles.SelectMany(role => role.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return roles.Select(mapper.ToRole).ToList().AsReadOnly();
  }
}
