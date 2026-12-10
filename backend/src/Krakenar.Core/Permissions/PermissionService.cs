using Krakenar.Core.Actors;
using Krakenar.Core.Configuration;
using Krakenar.Core.Sessions;
using Krakenar.Core.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Permissions;

public interface IPermissionService
{
  Task CheckAsync(string action, CancellationToken cancellationToken = default);
  Task CheckAsync(string action, object? resource, CancellationToken cancellationToken = default);
}

public class PermissionService : IPermissionService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IPermissionService, PermissionService>();
  }

  protected virtual IApplicationContext ApplicationContext { get; }

  public PermissionService(IApplicationContext applicationContext)
  {
    ApplicationContext = applicationContext;
  }

  public virtual async Task CheckAsync(string action, CancellationToken cancellationToken)
  {
    await CheckAsync(action, resource: null, cancellationToken);
  }
  public virtual async Task CheckAsync(string action, object? resource, CancellationToken cancellationToken)
  {
    bool isAllowed = false;

    EntityId? legacyEntity = null;
    if (resource is null)
    {
      isAllowed = await IsAllowedAsync(action, cancellationToken);
    }
    else if (resource is IEntityProvider legacyProvider)
    {
      legacyEntity = legacyProvider.GetEntityId();
      if (ApplicationContext.Realm?.Id == legacyEntity.RealmId)
      {
        isAllowed = await IsAllowedAsync(action, legacyEntity, cancellationToken);
      }
    }
    else if (resource is IEntityProvider2 provider)
    {
      EntityKey entity = provider.GetEntityKey();
      legacyEntity = new EntityId(entity.Type, entity.Id, entity.RealmId?.ToGuid());
      if (Equals(ApplicationContext.RealmId, entity.RealmId))
      {
        isAllowed = await IsAllowedAsync(action, legacyEntity, cancellationToken);
      }
    }

    ActingParty party = ApplicationContext.Party;
    if (party.Principal.RealmId.HasValue || (party.Subject is not null && party.Subject.Realm?.Id != ApplicationContext.Realm?.Id))
    {
      isAllowed = false;
    }

    if (!isAllowed)
    {
      throw new PermissionDeniedException(party, action, legacyEntity, ApplicationContext.Realm?.Id);
    }
  }

  protected virtual async Task<bool> IsAllowedAsync(string action, CancellationToken cancellationToken)
  {
    switch (action)
    {
      case Actions.CreateRealm:
      case Actions.CreateRole:
      case Actions.CreateUser:
        return true;
      default:
        return false;
    }
  }

  protected virtual async Task<bool> IsAllowedAsync(string action, EntityId entity, CancellationToken cancellationToken)
  {
    switch (action)
    {
      case Actions.Delete:
      case Actions.Update:
        return true;
      case Actions.Authenticate:
      case Actions.ChangePassword:
      case Actions.CreateSession:
      case Actions.Disable:
      case Actions.Enable:
      case Actions.RemoveIdentifier:
      case Actions.ResetPassword:
      case Actions.SaveIdentifier:
      case Actions.SignIn:
        return entity.Type == User.EntityType;
      case Actions.AssignRole:
      case Actions.UnassignRole:
        return entity.Type == User.EntityType;
      case Actions.Renew:
        return entity.Type == Session.EntityType;
      case Actions.RotateSigningKey:
        return entity.Type == ConfigurationAggregate.EntityType;
      case Actions.SignOut:
        return entity.Type == Session.EntityType || entity.Type == User.EntityType;
      default:
        return false;
    }
  }
  protected virtual async Task<bool> IsAllowedAsync(string action, EntityKey entity, CancellationToken cancellationToken)
  {
    switch (action)
    {
      case Actions.Delete:
      case Actions.Update:
        return true;
      case Actions.Authenticate:
      case Actions.ChangePassword:
      case Actions.CreateSession:
      case Actions.Disable:
      case Actions.Enable:
      case Actions.RemoveIdentifier:
      case Actions.ResetPassword:
      case Actions.SaveIdentifier:
      case Actions.SignIn:
        return entity.Type == User.EntityType;
      case Actions.AssignRole:
      case Actions.UnassignRole:
        return entity.Type == User.EntityType;
      case Actions.Renew:
        return entity.Type == Session.EntityType;
      case Actions.RotateSigningKey:
        return entity.Type == ConfigurationAggregate.EntityType;
      case Actions.SignOut:
        return entity.Type == Session.EntityType || entity.Type == User.EntityType;
      default:
        return false;
    }
  }
}
