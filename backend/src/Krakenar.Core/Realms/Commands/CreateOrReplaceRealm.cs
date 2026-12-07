using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Realms.Commands;

public record CreateOrReplaceRealmCommand(CreateOrReplaceRealmPayload Payload, Guid? Id) : ICommand<CreateOrReplaceRealmResult>;

public class CreateOrReplaceRealmCommandHandler : ICommandHandler<CreateOrReplaceRealmCommand, CreateOrReplaceRealmResult>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IRealmQuerier RealmQuerier { get; }
  protected virtual IRealmRepository RealmRepository { get; }

  public CreateOrReplaceRealmCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRealmQuerier realmQuerier,
    IRealmRepository realmRepository)
  {
    ApplicationContext = applicationContext;
    PermissionService = permissionService;
    RealmQuerier = realmQuerier;
    RealmRepository = realmRepository;
  }

  public virtual async Task<CreateOrReplaceRealmResult> HandleAsync(CreateOrReplaceRealmCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceRealmPayload payload = command.Payload;
    new CreateOrReplaceRealmValidator().ValidateAndThrow(payload);

    Realm? realm = command.Id.HasValue
      ? await RealmRepository.LoadAsync(command.Id.Value, cancellationToken)
      : null;

    bool created = false;
    if (realm is null)
    {
      await PermissionService.CheckAsync(Actions.CreateRealm, cancellationToken);

      string secret = string.Empty; // TODO(fpion): generate and encrypt
      realm = new Realm(payload.UniqueSlug, secret, command.Id);
      created = true;
    }
    else
    {
      await PermissionService.CheckAsync(Actions.Update, realm, cancellationToken);

      realm.SetUniqueSlug(payload.UniqueSlug);
    }

    realm.Update(new Optional<string>(payload.DisplayName), new Optional<string>(payload.Description), new Optional<string>(payload.Url));
    // TODO(fpion): set settings
    // TODO(fpion): set custom attributes

    if (created)
    {
      RealmRepository.Add(realm);
    }
    else
    {
      RealmRepository.Update(realm);
    }

    // TODO(fpion): 409 Conflict

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    RealmDto dto = await RealmQuerier.ReadAsync(realm, cancellationToken);
    return new CreateOrReplaceRealmResult(dto, created);
  }
}
