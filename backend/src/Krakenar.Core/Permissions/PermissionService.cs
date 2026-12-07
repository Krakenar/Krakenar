using Krakenar.Core.Actors;

namespace Krakenar.Core.Permissions;

public class PermissionService : IPermissionService
{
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

    Entity? entity = null;
    if (resource is null)
    {
      isAllowed = await IsAllowedAsync(action, cancellationToken);
    }
    else if (resource is IEntityProvider provider)
    {
      entity = provider.GetEntity();
      if (ApplicationContext.Realm?.Id == entity.RealmId)
      {
        isAllowed = await IsAllowedAsync(action, entity, cancellationToken);
      }
    }

    ActingParty party = ApplicationContext.Party;
    if (party.Principal.RealmId.HasValue || (party.Subject is not null && party.Subject.Realm?.Id != ApplicationContext.Realm?.Id))
    {
      isAllowed = false;
    }

    if (!isAllowed)
    {
      throw new PermissionDeniedException(party, action, entity, ApplicationContext.Realm?.Id);
    }
  }

  protected virtual async Task<bool> IsAllowedAsync(string action, CancellationToken cancellationToken)
  {
    switch (action)
    {
      case Actions.CreateRole:
        return true;
      default:
        return false;
    }
  }

  protected virtual async Task<bool> IsAllowedAsync(string action, Entity entity, CancellationToken cancellationToken)
  {
    switch (action)
    {
      case Actions.Delete:
      case Actions.Update:
        return true;
      default:
        return false;
    }
  }
}
