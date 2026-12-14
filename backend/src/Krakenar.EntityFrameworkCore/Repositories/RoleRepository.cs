using Krakenar.Core;
using Krakenar.Core.Roles;
using Krakenar.EntityFrameworkCore.Queriers;
using Krakenar.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class RoleRepository : IRoleRepository
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;
  private readonly IEventStore _eventStore;

  public RoleRepository(IApplicationContext applicationContext, KrakenarContext database, IEventStore eventStore)
  {
    _applicationContext = applicationContext;
    _database = database;
    _eventStore = eventStore;
  }

  public async Task<Role?> LoadAsync(RoleId id, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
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
    throw new NotImplementedException(); // TODO(fpion): implement
  }

  public async Task SaveAsync(Role role, CancellationToken cancellationToken)
  {
    await SaveAsync([role], cancellationToken);
  }

  public async Task SaveAsync(IEnumerable<Role> roles, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }
}
