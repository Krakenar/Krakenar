using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Encryption;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms.Validators;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Logitar.CQRS;

namespace Krakenar.Core.Realms.Commands;

public sealed record CreateOrReplaceRealmCommand(CreateOrReplaceRealmPayload Payload, Guid? Id) : ICommand<CreateOrReplaceRealmResult>;

internal sealed class CreateOrReplaceRealmCommandHandler : ICommandHandler<CreateOrReplaceRealmCommand, CreateOrReplaceRealmResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IRealmManager _realmManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ISecretManager _secretManager;

  public CreateOrReplaceRealmCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRealmManager realmManager,
    IRealmQuerier realmQuerier,
    IRealmRepository realmRepository,
    ISecretManager secretManager)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _realmManager = realmManager;
    _realmQuerier = realmQuerier;
    _realmRepository = realmRepository;
    _secretManager = secretManager;
  }

  public async Task<CreateOrReplaceRealmResult> HandleAsync(CreateOrReplaceRealmCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceRealmPayload payload = command.Payload;
    new CreateOrReplaceRealmValidator().ValidateAndThrow(payload);

    Realm? realm = command.Id.HasValue
      ? await _realmRepository.LoadAsync(command.Id.Value, cancellationToken)
      : null;
    Slug uniqueSlug = new(payload.UniqueSlug);
    UniqueNameSettings uniqueNameSettings = new(payload.UniqueNameSettings);
    PasswordSettings passwordSettings = new(payload.PasswordSettings);

    bool created = false;
    if (realm is null)
    {
      await _permissionService.CheckAsync(Actions.CreateRealm, cancellationToken);

      EncryptedString secret = _secretManager.Generate();

      realm = new Realm(
        uniqueSlug,
        secret,
        uniqueNameSettings,
        passwordSettings,
        payload.RequireUniqueEmail,
        payload.RequireConfirmedAccount,
        command.Id,
        createdOn: null,
        _applicationContext.Party);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, realm, cancellationToken);

      realm.SetUniqueSlug(uniqueSlug, changedOn: null, _applicationContext.Party);
    }

    realm.Update(
      new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName)),
      new Optional<Description>(Description.TryCreate(payload.Description)),
      new Optional<Url>(Url.TryCreate(payload.Url)),
      uniqueNameSettings,
      passwordSettings,
      payload.RequireUniqueEmail,
      payload.RequireConfirmedAccount,
      payload.CustomAttributes.ToValueObjects(),
      updatedOn: null,
      _applicationContext.Party);

    await _realmManager.EnsureUniqueAsync(realm, cancellationToken);

    if (created)
    {
      _realmRepository.Add(realm);
    }
    else
    {
      _realmRepository.Update(realm);
    }

    await _applicationContext.SaveChangesAsync(cancellationToken);

    RealmDto dto = await _realmQuerier.ReadAsync(realm, cancellationToken);
    return new CreateOrReplaceRealmResult(dto, created);
  }
}
