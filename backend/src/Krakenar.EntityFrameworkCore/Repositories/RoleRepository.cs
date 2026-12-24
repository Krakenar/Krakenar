using Krakenar.Core;
using Krakenar.Core.Roles;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Queriers;
using Krakenar.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class RoleRepository : Repository, IRoleRepository
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<RoleId>> _projectors;

  public RoleRepository(
    IApplicationContext applicationContext,
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<RoleId>> projectors) : base(eventStore)
  {
    _applicationContext = applicationContext;
    _database = database;
    _projectors = projectors;
  }

  public async Task<Role?> LoadAsync(RoleId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<Role>(id.StreamId, cancellationToken);
  }
  public async Task<Role?> LoadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Roles
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : await LoadAsync(new RoleId(streamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<Role>> LoadAsync(IEnumerable<RoleId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<Role>(ids.Select(id => id.StreamId), cancellationToken);
  }

  public async Task SaveAsync(Role role, CancellationToken cancellationToken)
  {
    await SaveAsync([role], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<Role> roles, CancellationToken cancellationToken)
  {
    foreach (Role role in roles)
    {
      if (role.HasChanges)
      {
        EventStore.Append(role.StreamId, role.Changes);

        foreach (IProjector<RoleId> projector in _projectors)
        {
          await projector.ProjectAsync(role.Id, role.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (Role role in roles)
    {
      role.ClearChanges();
    }
  }
}
