using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.Core.Roles;
using Krakenar.Core.Users;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Queriers;
using Krakenar.Infrastructure.Events;
using Logitar;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class UserRepository : Repository, IUserRepository
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<UserId>> _projectors;

  public UserRepository(
    IApplicationContext applicationContext,
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<UserId>> projectors) : base(eventStore)
  {
    _applicationContext = applicationContext;
    _database = database;
    _projectors = projectors;
  }

  public async Task AuthenticateAsync(User user, CancellationToken cancellationToken)
  {
    DateTime authenticatedOn = _applicationContext.Timestamp.AsUniversalTime();
    await _database.Users
      .Where(x => x.StreamId == user.Id.Value && (x.AuthenticatedOn == null || x.AuthenticatedOn < authenticatedOn))
      .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.AuthenticatedOn, authenticatedOn), cancellationToken);
  }

  public async Task<User?> LoadAsync(UserId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<User>(id.StreamId, cancellationToken);
  }
  public async Task<User?> LoadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Users
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : await LoadAsync(new UserId(streamId), cancellationToken);
  }
  public async Task<User?> LoadAsync(CustomIdentifierDto customIdentifier, CancellationToken cancellationToken)
  {
    string key = customIdentifier.Key.Trim();
    string value = customIdentifier.Value.Trim();

    string? streamId = await _database.Users
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.Identifiers.Any(identifier => identifier.Key == key && identifier.Value == value))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : await LoadAsync(new UserId(streamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<User>> LoadAsync(IEnumerable<UserId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<User>(ids.Select(id => id.StreamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<User>> LoadAsync(IEmail email, CancellationToken cancellationToken)
  {
    string[] streamIds = await _database.Users
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.EmailAddressNormalized == Email.Normalize(email.Address))
      .Select(x => x.StreamId)
      .ToArrayAsync(cancellationToken);
    return await LoadAsync(streamIds.Select(streamId => new UserId(streamId)), cancellationToken);
  }
  public async Task<IReadOnlyCollection<User>> LoadAsync(RoleId roleId, CancellationToken cancellationToken)
  {
    string[] streamIds = await _database.Users
      .Where(x => x.Roles.Any(y => y.Role!.StreamId == roleId.Value))
      .Select(x => x.StreamId)
      .ToArrayAsync(cancellationToken);
    return await LoadAsync(streamIds.Select(streamId => new UserId(streamId)), cancellationToken);
  }

  public async Task SaveAsync(User user, CancellationToken cancellationToken)
  {
    await SaveAsync([user], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<User> users, CancellationToken cancellationToken)
  {
    foreach (User user in users)
    {
      if (user.HasChanges)
      {
        EventStore.Append(user.StreamId, user.Changes);

        foreach (IProjector<UserId> projector in _projectors)
        {
          await projector.ProjectAsync(user.Id, user.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (User user in users)
    {
      user.ClearChanges();
    }
  }
}
