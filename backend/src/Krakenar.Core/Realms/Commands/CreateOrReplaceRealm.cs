using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Encryption;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms.Validators;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;

namespace Krakenar.Core.Realms.Commands;

public sealed record CreateOrReplaceRealmCommand(CreateOrReplaceRealmPayload Payload, Guid? Id) : ICommand<CreateOrReplaceRealmResult>;

internal sealed class CreateOrReplaceRealmCommandHandler : ICommandHandler<CreateOrReplaceRealmCommand, CreateOrReplaceRealmResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IPermissionService _permissionService;
  private readonly IRealmManager _realmManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;

  public CreateOrReplaceRealmCommandHandler(
    IApplicationContext applicationContext,
    IEncryptionManager encryptionManager,
    IPermissionService permissionService,
    IRealmManager realmManager,
    IRealmQuerier realmQuerier,
    IRealmRepository realmRepository,
    ITokenManager tokenManager)
  {
    _applicationContext = applicationContext;
    _encryptionManager = encryptionManager;
    _permissionService = permissionService;
    _realmManager = realmManager;
    _realmQuerier = realmQuerier;
    _realmRepository = realmRepository;
    _tokenManager = tokenManager;
  }

  public async Task<CreateOrReplaceRealmResult> HandleAsync(CreateOrReplaceRealmCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceRealmPayload payload = command.Payload;
    new CreateOrReplaceRealmValidator().ValidateAndThrow(payload);

    RealmId realmId = RealmId.NewId();
    Realm? realm = null;
    if (command.Id.HasValue)
    {
      realmId = new RealmId(command.Id.Value);
      realm = await _realmRepository.LoadAsync(realmId, cancellationToken);
    }

    Slug uniqueSlug = new(payload.UniqueSlug);
    UniqueNameSettings uniqueNameSettings = UniqueNameSettings.Create(payload.UniqueNameSettings);
    PasswordSettings passwordSettings = PasswordSettings.Create(payload.PasswordSettings);

    bool created = false;
    if (realm is null)
    {
      await _permissionService.CheckAsync(Actions.CreateRealm, cancellationToken);

      string secret = _tokenManager.GenerateSecret();
      SigningKey signingKey = new(_encryptionManager.Encrypt(secret));
      realm = new Realm(
        realmId,
        uniqueSlug,
        signingKey,
        uniqueNameSettings,
        passwordSettings,
        payload.RequireUniqueEmail,
        payload.RequireConfirmedAccount,
        _applicationContext.Timestamp,
        _applicationContext.Party);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, realm, cancellationToken);

      realm.SetUniqueSlug(uniqueSlug, _applicationContext.Timestamp, _applicationContext.Party);
    }

    realm.Update(
      new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName)),
      new Optional<Description>(Description.TryCreate(payload.Description)),
      new Optional<Url>(Url.TryCreate(payload.Url)),
      uniqueNameSettings,
      passwordSettings,
      payload.RequireUniqueEmail,
      payload.RequireConfirmedAccount,
      CustomAttributesHelper.ToDictionary(payload.CustomAttributes),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _realmManager.SaveAsync(realm, cancellationToken);

    RealmDto dto = await _realmQuerier.ReadAsync(realm, cancellationToken);
    return new CreateOrReplaceRealmResult(dto, created);
  }
}
