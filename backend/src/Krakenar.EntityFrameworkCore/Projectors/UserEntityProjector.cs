using Krakenar.Core;
using Krakenar.Core.Roles;
using Krakenar.Core.Users;
using Krakenar.Core.Users.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class UserEntityProjector : IProjector<UserId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public UserEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(UserId userId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    UserEntity? user = await _database.Users.AsSplitQuery()
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Role)
      .SingleOrDefaultAsync(x => x.StreamId == userId.Value, cancellationToken);
    ActorEntity? actor = await _database.Actors.SingleOrDefaultAsync(x => x.Key == userId.Value, cancellationToken);

    bool deleted = false;
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is UserCreated created)
      {
        if (user is not null)
        {
          throw new InvalidStreamVersionException(user, expectedVersion);
        }

        user = new UserEntity(userId, _applicationContext.RealmRowId, created);
        _database.Users.Add(user);
      }
      else if (user is null)
      {
        throw new InvalidStreamVersionException(userId.Value, expectedVersion);
      }
      else if (user.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(user, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case UserAddressChanged addressChanged:
            user.Apply(addressChanged);
            break;
          case UserDeleted:
            deleted = true;
            _database.Users.Remove(user);
            break;
          case UserDisabled disabled:
            user.Apply(disabled);
            break;
          case UserEmailChanged emailChanged:
            user.Apply(emailChanged);
            break;
          case UserEnabled enabled:
            user.Apply(enabled);
            break;
          case UserIdentifierChanged identifierChanged:
            user.Apply(identifierChanged);
            break;
          case UserIdentifierRemoved identifierRemoved:
            user.Apply(identifierRemoved);
            break;
          case UserPasswordChanged passwordChanged:
            user.Apply(passwordChanged);
            break;
          case UserPasswordRemoved passwordRemoved:
            user.Apply(passwordRemoved);
            break;
          case UserPasswordReset passwordReset:
            user.Apply(passwordReset);
            break;
          case UserPasswordSet passwordSet:
            user.Apply(passwordSet);
            break;
          case UserPhoneChanged phoneChanged:
            user.Apply(phoneChanged);
            break;
          case UserRoleAssigned roleAssigned:
            RoleEntity role = await FindRoleAsync(roleAssigned.RoleId, cancellationToken);
            user.Apply(role, roleAssigned);
            break;
          case UserRoleUnassigned roleUnassigned:
            user.Apply(roleUnassigned);
            break;
          case UserUniqueNameChanged uniqueNameChanged:
            user.Apply(uniqueNameChanged);
            break;
          case UserUpdated updated:
            user.Apply(updated);
            break;
          default:
            throw new EventNotSupportedException<UserEntity>(change);
        }
      }
    }

    if (user is not null)
    {
      if (actor is null)
      {
        actor = new ActorEntity(user);
        _database.Actors.Add(actor);
      }
      else
      {
        actor.Update(user);
      }

      if (deleted)
      {
        actor.Delete();
      }
    }
  }

  private async Task<RoleEntity> FindRoleAsync(RoleId roleId, CancellationToken cancellationToken)
  {
    return await _database.Roles.SingleOrDefaultAsync(x => x.StreamId == roleId.Value, cancellationToken)
      ?? throw new InvalidOperationException($"The role entity 'StreamId={roleId}' was not found.");
  }
}
