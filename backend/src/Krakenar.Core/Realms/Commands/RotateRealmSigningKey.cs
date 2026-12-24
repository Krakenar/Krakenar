using Krakenar.Contracts.Realms;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Encryption;
using Krakenar.Core.Permissions;
using Krakenar.Core.Tokens;

namespace Krakenar.Core.Realms.Commands;

public sealed record RotateRealmSigningKeyCommand(Guid Id) : ICommand<RealmDto>;

internal sealed class RotateRealmSigningKeyCommandHandler : ICommandHandler<RotateRealmSigningKeyCommand, RealmDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IPermissionService _permissionService;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;

  public RotateRealmSigningKeyCommandHandler(
    IApplicationContext applicationContext,
    IEncryptionManager encryptionManager,
    IPermissionService permissionService,
    IRealmQuerier realmQuerier,
    IRealmRepository realmRepository,
    ITokenManager tokenManager)
  {
    _applicationContext = applicationContext;
    _encryptionManager = encryptionManager;
    _permissionService = permissionService;
    _realmQuerier = realmQuerier;
    _realmRepository = realmRepository;
    _tokenManager = tokenManager;
  }

  public async Task<RealmDto> HandleAsync(RotateRealmSigningKeyCommand command, CancellationToken cancellationToken)
  {
    RealmId realmId = new(command.Id);
    Realm realm = await _realmRepository.LoadAsync(realmId, cancellationToken)
      ?? throw new EntityNotFoundException(realmId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.RotateSigningKey, realm, cancellationToken);

    string secret = _tokenManager.GenerateSecret();
    SigningKey signingKey = new(_encryptionManager.Encrypt(secret));
    realm.RotateSigningKey(signingKey, _applicationContext.Timestamp, _applicationContext.Party);

    await _realmRepository.SaveAsync(realm, cancellationToken);

    return await _realmQuerier.ReadAsync(realm, cancellationToken);
  }
}
