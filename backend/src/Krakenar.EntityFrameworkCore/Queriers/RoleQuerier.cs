using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Roles;
using Krakenar.EntityFrameworkCore.Actors;
using Krakenar.EntityFrameworkCore.Entities;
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
    string? streamId = await _database.Roles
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
    throw new NotImplementedException(); // TODO(fpion): implement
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
