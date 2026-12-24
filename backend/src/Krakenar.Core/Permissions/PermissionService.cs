using Krakenar.Core.Actors;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.Contents;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders;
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

    EntityKey? entity = null;
    if (resource is null)
    {
      isAllowed = await IsAllowedAsync(action, cancellationToken);
    }
    else if (resource is IEntityProvider provider)
    {
      entity = provider.GetEntityKey();
      if (Equals(ApplicationContext.RealmId, entity.RealmId))
      {
        isAllowed = await IsAllowedAsync(action, entity, cancellationToken);
      }
    }

    ActingParty party = ApplicationContext.Party;
    if (party.Principal.RealmId is not null || (party.Subject is not null && !Equals(party.Subject.RealmId, ApplicationContext.RealmId)))
    {
      isAllowed = false;
    }

    if (!isAllowed)
    {
      throw new PermissionDeniedException(party, action, entity, ApplicationContext.RealmId);
    }
  }

  protected virtual async Task<bool> IsAllowedAsync(string action, CancellationToken cancellationToken)
  {
    switch (action)
    {
      case Actions.CreateApiKey:
      case Actions.CreateContent:
      case Actions.CreateContentType:
      case Actions.CreateFieldType:
      case Actions.CreateLanguage:
      case Actions.CreateOneTimePassword:
      case Actions.CreateRealm:
      case Actions.CreateRole:
      case Actions.CreateSender:
      case Actions.CreateTemplate:
      case Actions.CreateToken:
      case Actions.CreateUser:
      case Actions.ValidateToken:
        return true;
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
        return entity.Type == ApiKey.EntityType || entity.Type == User.EntityType;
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
        return entity.Type == ApiKey.EntityType || entity.Type == User.EntityType;
      case Actions.Cancel:
        return entity.Type == Message.EntityType;
      case Actions.Publish:
      case Actions.Unpublish:
        return entity.Type == Content.EntityType;
      case Actions.Renew:
        return entity.Type == Session.EntityType;
      case Actions.RotateSigningKey:
        return entity.Type == Realm.EntityType;
      case Actions.SetDefault:
        return entity.Type == Language.EntityType || entity.Type == Sender.EntityType;
      case Actions.SignOut:
        return entity.Type == Session.EntityType || entity.Type == User.EntityType;
      case Actions.Validate:
        return entity.Type == OneTimePassword.EntityType;
      default:
        return false;
    }
  }
}
