using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Realms.Commands;

public sealed record CreateOrReplaceRealmCommand(CreateOrReplaceRealmPayload Payload, Guid? Id) : ICommand<CreateOrReplaceRealmResult>;

internal sealed class CreateOrReplaceRealmCommandHandler : ICommandHandler<CreateOrReplaceRealmCommand, CreateOrReplaceRealmResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;

  public CreateOrReplaceRealmCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRealmQuerier realmQuerier,
    IRealmRepository realmRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _realmQuerier = realmQuerier;
    _realmRepository = realmRepository;
  }

  public async Task<CreateOrReplaceRealmResult> HandleAsync(CreateOrReplaceRealmCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceRealmPayload payload = command.Payload;
    new CreateOrReplaceRealmValidator().ValidateAndThrow(payload);

    Realm? realm = command.Id.HasValue
      ? await _realmRepository.LoadAsync(command.Id.Value, cancellationToken)
      : null;

    bool created = false;
    if (realm is null)
    {
      await _permissionService.CheckAsync(Actions.CreateRealm, cancellationToken);

      string secret = string.Empty; // TODO(fpion): generate and encrypt
      realm = new Realm(payload.UniqueSlug, secret, command.Id);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, realm, cancellationToken);

      realm.SetUniqueSlug(payload.UniqueSlug);
    }

    realm.Update(new Optional<string>(payload.DisplayName), new Optional<string>(payload.Description), new Optional<string>(payload.Url));
    // TODO(fpion): set settings
    // TODO(fpion): set custom attributes

    if (created)
    {
      _realmRepository.Add(realm);
    }
    else
    {
      _realmRepository.Update(realm);
    }

    // TODO(fpion): 409 Conflict

    await _applicationContext.SaveChangesAsync(cancellationToken);

    RealmDto dto = await _realmQuerier.ReadAsync(realm, cancellationToken);
    return new CreateOrReplaceRealmResult(dto, created);
  }
}
